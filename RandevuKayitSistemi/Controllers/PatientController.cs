using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RandevuKayitSistemi.Data;
using RandevuKayitSistemi.Helpers;
using RandevuKayitSistemi.Models;
using RandevuKayitSistemi.Services;
using RandevuKayitSistemi.ViewModels;

namespace RandevuKayitSistemi.Controllers
{
    // Bu controller'daki tüm sayfalar yalnızca Hasta rolüne açıktır.
    [Authorize(Roles = Roles.Hasta)]
    public class PatientController : Controller
    {
        // Randevu en fazla bugünden itibaren 60 gün sonrasına alınabilir.
        public const int MaxDaysAhead = 60;

        private readonly AppDbContext _context;
        private readonly SlotService _slotService;

        public PatientController(AppDbContext context, SlotService slotService)
        {
            _context = context;
            _slotService = slotService;
        }

        // GET: /Patient/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var patientId = User.GetUserId();
            var now = DateTime.Now;

            var appointments = await _context.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d!.User)
                .Include(a => a.Doctor).ThenInclude(d => d!.Clinic)
                .Where(a => a.PatientId == patientId)
                .ToListAsync();

            var upcoming = appointments
                .Where(a => a.Status == AppointmentStatus.Onaylandi && a.AppointmentDate + a.AppointmentTime > now)
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                .ToList();

            var model = new PatientDashboardViewModel
            {
                FullName = User.Identity?.Name ?? string.Empty,
                Upcoming = upcoming.Take(3).ToList(),
                ActiveCount = upcoming.Count,
                PastCount = appointments.Count(a => a.Status == AppointmentStatus.Onaylandi && a.AppointmentDate + a.AppointmentTime <= now),
                CancelledCount = appointments.Count(a => a.Status == AppointmentStatus.IptalEdildi)
            };

            return View(model);
        }

        // GET: /Patient/CreateAppointment  (Poliklinik -> Doktor -> Tarih -> Saat)
        [HttpGet]
        public async Task<IActionResult> CreateAppointment(int? clinicId, int? doctorId, DateTime? date)
        {
            var model = new CreateAppointmentViewModel
            {
                ClinicId = clinicId,
                Date = date?.Date ?? DateTime.Today
            };

            // Geçmiş tarih seçilemez.
            if (model.Date < DateTime.Today)
            {
                model.Date = DateTime.Today;
                if (TempData.Peek("Error") == null)
                {
                    TempData["Error"] = "Geçmiş bir tarihe randevu alınamaz. Tarih bugün olarak ayarlandı.";
                }
            }

            // 60 günden ileri tarih seçilemez.
            var lastDay = DateTime.Today.AddDays(MaxDaysAhead);
            if (model.Date > lastDay)
            {
                model.Date = lastDay;
                if (TempData.Peek("Error") == null)
                {
                    TempData["Error"] = $"Randevular en fazla {MaxDaysAhead} gün sonrasına alınabilir. Tarih {DisplayHelper.FormatDate(lastDay)} olarak ayarlandı.";
                }
            }

            model.Clinics = await _context.Clinics
                .Where(c => c.IsActive)
                .OrderBy(c => c.ClinicName)
                .ToListAsync();

            // Randevu verilebilen poliklinikler: en az bir aktif doktoru ve o doktorun aktif çalışma saati olanlar.
            model.BookableClinicIds = (await _context.DoctorSchedules
                    .Where(s => s.IsActive && s.Doctor!.IsActive && s.Doctor.Clinic!.IsActive)
                    .Select(s => s.Doctor!.ClinicId)
                    .Distinct()
                    .ToListAsync())
                .ToHashSet();

            // Pasif (listede olmayan) bir poliklinik adresten elle açılmaya çalışılırsa seçim sıfırlanır.
            if (clinicId.HasValue && !model.Clinics.Any(c => c.Id == clinicId.Value))
            {
                TempData["Error"] = "Seçilen poliklinik şu anda randevu kabul etmiyor. Lütfen listeden bir poliklinik seçin.";
                model.ClinicId = null;
                clinicId = null;
                doctorId = null;
            }

            // Hastanın poliklinik bazında yaklaşan randevuları (poliklinik kartlarında ve kural kontrolünde kullanılır)
            model.UpcomingByClinic = await GetUpcomingByClinicAsync(User.GetUserId());

            // Bu poliklinikte zaten yaklaşan randevusu varsa doktor ve saat listesi hazırlanmaz.
            if (model.ExistingInSelectedClinic != null)
            {
                return View(model);
            }

            if (clinicId.HasValue)
            {
                model.Doctors = await _context.Doctors
                    .Include(d => d.User)
                    .Where(d => d.ClinicId == clinicId.Value && d.IsActive)
                    .OrderBy(d => d.User!.FullName)
                    .ToListAsync();

                var doctorIds = model.Doctors.Select(d => d.Id).ToList();
                model.SchedulesByDoctor = (await _context.DoctorSchedules
                        .Where(s => doctorIds.Contains(s.DoctorId) && s.IsActive)
                        .ToListAsync())
                    .GroupBy(s => s.DoctorId)
                    .ToDictionary(g => g.Key, g => g.OrderBy(s => ((int)s.DayOfWeek + 6) % 7).ThenBy(s => s.StartTime).ToList());

                // Seçilen doktor bu poliklinikte değilse veya çalışma saati yoksa seçim sıfırlanır.
                if (doctorId.HasValue && model.Doctors.Any(d => d.Id == doctorId.Value) && model.SchedulesByDoctor.ContainsKey(doctorId.Value))
                {
                    model.DoctorId = doctorId;
                    model.SelectedDoctor = model.Doctors.First(d => d.Id == doctorId.Value);

                    model.DoctorSchedules = await _context.DoctorSchedules
                        .Where(s => s.DoctorId == doctorId.Value && s.IsActive)
                        .ToListAsync();

                    // Tarih seçilmeden doktor seçildiyse, doktorun boş saati olan ilk günü otomatik seçilir (14 gün içinde).
                    if (!date.HasValue)
                    {
                        for (var i = 0; i < 14; i++)
                        {
                            var candidate = DateTime.Today.AddDays(i);
                            var candidateSlots = await _slotService.GetSlotsAsync(doctorId.Value, candidate, User.GetUserId());
                            if (candidateSlots.Any(s => s.State == SlotState.Uygun))
                            {
                                model.Date = candidate;
                                break;
                            }
                        }
                    }

                    model.Slots = await _slotService.GetSlotsAsync(doctorId.Value, model.Date, User.GetUserId());
                }
            }

            return View(model);
        }

        // POST: /Patient/CreateAppointment  (createAppointment - çift yönlü çakışma kontrollü)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAppointment(int doctorId, DateTime date, TimeSpan time)
        {
            var patientId = User.GetUserId();
            var day = date.Date;

            var doctor = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Clinic)
                .FirstOrDefaultAsync(d => d.Id == doctorId);

            IActionResult BackToForm(string message)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(CreateAppointment), null, new
                {
                    clinicId = doctor?.ClinicId,
                    doctorId,
                    date = day.ToString("yyyy-MM-dd")
                }, "adim-4");
            }

            // 1) Doktor ve poliklinik aktif olmalı
            if (doctor == null || !doctor.IsActive || doctor.Clinic == null || !doctor.Clinic.IsActive)
            {
                TempData["Error"] = "Seçilen doktor şu anda randevu kabul etmiyor.";
                return RedirectToAction(nameof(CreateAppointment));
            }

            // 2) Geçmiş tarih ve saate randevu alınamaz
            if (day + time <= DateTime.Now)
            {
                return BackToForm("Geçmiş bir tarih veya saate randevu alınamaz. Lütfen ileri bir saat seçin.");
            }

            // 2b) En fazla 60 gün sonrasına randevu alınabilir
            if (day > DateTime.Today.AddDays(MaxDaysAhead))
            {
                return BackToForm($"Randevular en fazla {MaxDaysAhead} gün sonrasına alınabilir.");
            }

            // 3) Saat, doktorun çalışma programından üretilen slotlardan biri olmalı
            var slots = await _slotService.GetSlotsAsync(doctorId, day, patientId);
            var slot = slots.FirstOrDefault(s => s.Time == time);
            if (slot == null)
            {
                return BackToForm("Seçilen saat, doktorun çalışma saatleri içinde değil. Lütfen listeden uygun bir saat seçin.");
            }

            // Randevunun kaplayacağı aralık: başlangıç + doktorun o günkü randevu süresi
            var end = slot.End;

            // 4) Doktor çakışması: doktorun bu aralıkla kesişen onaylı randevusu var mı?
            var doctorBusy = (await _slotService.GetBusyRangesAsync(a => a.DoctorId == doctorId, day))
                .Any(r => r.Overlaps(time, end));
            if (doctorBusy)
            {
                return BackToForm("Bu saat doludur. Lütfen başka bir saat seçin.");
            }

            // 5) Hasta çakışması: hastanın (hangi doktordan olursa olsun) bu aralıkla kesişen randevusu var mı?
            //    Ör. 10:00-10:30 randevusu olan hasta başka doktordan 10:15'i alamaz.
            var patientBusy = (await _slotService.GetBusyRangesAsync(a => a.PatientId == patientId, day))
                .Any(r => r.Overlaps(time, end));
            if (patientBusy)
            {
                return BackToForm("Bu saat aralığında başka bir randevunuz bulunduğu için yeni randevu oluşturamazsınız.");
            }

            // 6) Aynı poliklinikten aynı anda yalnızca bir yaklaşan randevu alınabilir (MHRS kuralı):
            //    aynı gün farklı saat, aynı poliklinikteki başka doktor veya sınırsız ileri tarihli randevu engellenir.
            var existing = (await GetUpcomingByClinicAsync(patientId)).GetValueOrDefault(doctor.ClinicId);
            if (existing != null)
            {
                TempData["Error"] = $"{doctor.Clinic.ClinicName} polikliniğinde zaten {DisplayHelper.FormatDate(existing.AppointmentDate)} {DisplayHelper.FormatTime(existing.AppointmentTime)} tarihli randevunuz var. " +
                                    "Aynı poliklinikten aynı anda yalnızca bir randevu alabilirsiniz; yeni randevu için önce mevcut randevunuzun saatinin geçmesi veya iptal edilmesi gerekir.";
                return RedirectToAction(nameof(CreateAppointment), null, new { clinicId = doctor.ClinicId }, "adim-2");
            }

            var appointment = new Appointment
            {
                PatientId = patientId,
                DoctorId = doctorId,
                AppointmentDate = day,
                AppointmentTime = time,
                DurationMinutes = slot.DurationMinutes,
                Status = AppointmentStatus.Onaylandi
            };
            _context.Appointments.Add(appointment);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Aynı saniyede iki kişi aynı saati seçerse veritabanındaki Filtered Unique Index ikinci kaydı engeller.
                return BackToForm("Bu saat az önce başka bir hasta tarafından alındı veya aynı saatte başka bir randevunuz var. Lütfen başka bir saat seçin.");
            }

            TempData["Success"] = $"Randevunuz oluşturuldu: {DisplayHelper.FormatDate(day)} {DisplayHelper.FormatTime(time)} - " +
                                  $"{doctor.Title} {doctor.User?.FullName} ({doctor.Clinic.ClinicName}).";
            return RedirectToAction(nameof(MyAppointments));
        }

        // Hastanın yaklaşan (onaylı, saati gelmemiş) randevuları; poliklinik başına en yakını.
        private async Task<Dictionary<int, Appointment>> GetUpcomingByClinicAsync(int patientId)
        {
            var now = DateTime.Now;
            var today = DateTime.Today;
            var list = await _context.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d!.User)
                .Where(a => a.PatientId == patientId &&
                            a.Status == AppointmentStatus.Onaylandi && a.AppointmentDate >= today)
                .ToListAsync();

            return list
                .Where(a => a.AppointmentDate + a.AppointmentTime > now)
                .GroupBy(a => a.Doctor!.ClinicId)
                .ToDictionary(g => g.Key, g => g.OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).First());
        }

        // GET: /Patient/MyAppointments?tab=upcoming|past|cancelled
        public async Task<IActionResult> MyAppointments(string? tab)
        {
            var patientId = User.GetUserId();
            var now = DateTime.Now;

            var appointments = await _context.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d!.User)
                .Include(a => a.Doctor).ThenInclude(d => d!.Clinic)
                .Where(a => a.PatientId == patientId)
                .ToListAsync();

            var model = new PatientAppointmentsViewModel
            {
                Tab = tab == "past" || tab == "cancelled" ? tab : "upcoming",
                // Yaklaşan: onaylı ve saati gelmemiş (en yakın üstte)
                Upcoming = appointments
                    .Where(a => a.Status == AppointmentStatus.Onaylandi && a.AppointmentDate + a.AppointmentTime > now)
                    .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).ToList(),
                // Geçmiş: onaylı ve saati geçmiş (en yeni üstte)
                Past = appointments
                    .Where(a => a.Status == AppointmentStatus.Onaylandi && a.AppointmentDate + a.AppointmentTime <= now)
                    .OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentTime).ToList(),
                Cancelled = appointments
                    .Where(a => a.Status == AppointmentStatus.IptalEdildi)
                    .OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentTime).ToList()
            };

            return View(model);
        }

        // POST: /Patient/CancelAppointment  (cancelAppointment)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int id)
        {
            var patientId = User.GetUserId();

            // Hasta yalnızca kendi randevusunu iptal edebilir.
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == patientId);

            if (appointment == null)
            {
                TempData["Error"] = "Randevu bulunamadı.";
                return RedirectToAction(nameof(MyAppointments));
            }

            if (appointment.Status != AppointmentStatus.Onaylandi)
            {
                TempData["Error"] = "Bu randevu zaten iptal edilmiş.";
                return RedirectToAction(nameof(MyAppointments));
            }

            // Geçmiş tarihli randevular iptal edilemez.
            if (appointment.AppointmentDate + appointment.AppointmentTime <= DateTime.Now)
            {
                TempData["Error"] = "Geçmiş tarihli randevular iptal edilemez.";
                return RedirectToAction(nameof(MyAppointments));
            }

            // Durum "İptal Edildi" olunca kayıt Filtered Unique Index'in dışına çıkar ve saat tekrar alınabilir.
            appointment.Status = AppointmentStatus.IptalEdildi;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{DisplayHelper.FormatDate(appointment.AppointmentDate)} {DisplayHelper.FormatTime(appointment.AppointmentTime)} tarihli randevunuz iptal edildi. Bu saat tekrar randevuya açıldı.";
            return RedirectToAction(nameof(MyAppointments));
        }
    }
}
