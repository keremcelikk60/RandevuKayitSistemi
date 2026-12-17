using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RandevuKayitSistemi.Data;
using RandevuKayitSistemi.Models;
using RandevuKayitSistemi.ViewModels;

namespace RandevuKayitSistemi.Controllers
{
    // manageSystem: Bu controller'daki tüm sayfalar yalnızca Yönetici rolüne açıktır.
    [Authorize(Roles = Roles.Yonetici)]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AdminController(AppDbContext context, IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // Aktif randevu: onaylanmış ve saati henüz gelmemiş randevu (Hasta ve Doktor panelleriyle aynı tanım).
        private IQueryable<Appointment> ActiveAppointments()
        {
            var today = DateTime.Today;
            var nowTime = DateTime.Now.TimeOfDay;
            return _context.Appointments.Where(a => a.Status == AppointmentStatus.Onaylandi &&
                (a.AppointmentDate > today || (a.AppointmentDate == today && a.AppointmentTime > nowTime)));
        }

        public IActionResult Index() => RedirectToAction(nameof(Clinics));

        // =====================================================================
        // POLİKLİNİKLER  (/Admin/Clinics)
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Clinics(int? editId)
        {
            var form = new Clinic();
            if (editId.HasValue)
            {
                form = await _context.Clinics.FindAsync(editId.Value) ?? new Clinic();
            }

            return View(await BuildClinicsPage(form));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveClinic([Bind(Prefix = "Form")] Clinic form)
        {
            // Yaklaşan randevusu olan aktif poliklinik pasif yapılamaz (hastalar randevusuz kalmasın).
            if (form.Id > 0 && !form.IsActive &&
                await _context.Clinics.AnyAsync(c => c.Id == form.Id && c.IsActive))
            {
                var count = await ActiveAppointments().CountAsync(a => a.Doctor!.ClinicId == form.Id);
                if (count > 0)
                {
                    ModelState.AddModelError(string.Empty, $"Bu poliklinikte {count} adet yaklaşan randevu bulunduğu için poliklinik pasif yapılamaz. Randevuların tarihi geçtikten veya iptal edildikten sonra tekrar deneyin.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(nameof(Clinics), await BuildClinicsPage(form));
            }

            form.HospitalName = form.HospitalName.Trim();
            form.ClinicName = form.ClinicName.Trim();
            form.Description = form.Description?.Trim();

            if (form.Id == 0)
            {
                _context.Clinics.Add(form);
                TempData["Success"] = $"\"{form.ClinicName}\" polikliniği eklendi.";
            }
            else
            {
                var clinic = await _context.Clinics.FindAsync(form.Id);
                if (clinic == null)
                {
                    TempData["Error"] = "Poliklinik bulunamadı.";
                    return RedirectToAction(nameof(Clinics));
                }

                clinic.HospitalName = form.HospitalName;
                clinic.ClinicName = form.ClinicName;
                clinic.Description = form.Description;
                clinic.IsActive = form.IsActive;
                TempData["Success"] = $"\"{form.ClinicName}\" polikliniği güncellendi.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Clinics));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteClinic(int id)
        {
            var clinic = await _context.Clinics.FindAsync(id);
            if (clinic == null)
            {
                TempData["Error"] = "Poliklinik bulunamadı.";
                return RedirectToAction(nameof(Clinics));
            }

            // Silme koruması 1: polikliniğe bağlı doktorların aktif randevusu varsa silinemez.
            if (await ActiveAppointments().AnyAsync(a => a.Doctor!.ClinicId == id))
            {
                TempData["Error"] = $"\"{clinic.ClinicName}\" polikliniğinde yaklaşan randevular bulunduğu için silinemez.";
                return RedirectToAction(nameof(Clinics));
            }

            // Silme koruması 2: polikliniğe bağlı doktor varsa silinemez (veritabanında da Restrict kuralı var).
            if (await _context.Doctors.AnyAsync(d => d.ClinicId == id))
            {
                TempData["Error"] = $"\"{clinic.ClinicName}\" polikliniğine bağlı doktorlar bulunduğu için silinemez. İsterseniz polikliniği pasif yapabilirsiniz.";
                return RedirectToAction(nameof(Clinics));
            }

            _context.Clinics.Remove(clinic);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"\"{clinic.ClinicName}\" polikliniği silinemedi. Polikliniğe bağlı kayıtlar olabilir.";
                return RedirectToAction(nameof(Clinics));
            }
            TempData["Success"] = $"\"{clinic.ClinicName}\" polikliniği silindi.";
            return RedirectToAction(nameof(Clinics));
        }

        private async Task<ClinicsPageViewModel> BuildClinicsPage(Clinic form)
        {
            var today = DateTime.Today;
            var nowTime = DateTime.Now.TimeOfDay;
            var rows = await _context.Clinics
                .OrderBy(c => c.HospitalName).ThenBy(c => c.ClinicName)
                .Select(c => new ClinicRow
                {
                    Clinic = c,
                    DoctorCount = _context.Doctors.Count(d => d.ClinicId == c.Id),
                    ActiveAppointmentCount = _context.Appointments.Count(a =>
                        a.Doctor!.ClinicId == c.Id && a.Status == AppointmentStatus.Onaylandi &&
                        (a.AppointmentDate > today || (a.AppointmentDate == today && a.AppointmentTime > nowTime)))
                })
                .ToListAsync();

            return new ClinicsPageViewModel { Form = form, Clinics = rows };
        }

        // =====================================================================
        // DOKTORLAR  (/Admin/Doctors)
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Doctors(int? editId)
        {
            var form = new DoctorFormViewModel();
            if (editId.HasValue)
            {
                var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == editId.Value);
                if (doctor != null && doctor.User != null)
                {
                    form = new DoctorFormViewModel
                    {
                        Id = doctor.Id,
                        FullName = doctor.User.FullName,
                        UserName = doctor.User.UserName,
                        Phone = doctor.User.Phone,
                        Email = doctor.User.Email,
                        ClinicId = doctor.ClinicId,
                        Title = doctor.Title,
                        IsActive = doctor.IsActive
                    };
                }
            }

            return View(await BuildDoctorsPage(form));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDoctor([Bind(Prefix = "Form")] DoctorFormViewModel form)
        {
            if (form.Id == 0 && string.IsNullOrWhiteSpace(form.Password))
            {
                ModelState.AddModelError("Form.Password", "Yeni doktor için parola zorunludur.");
            }

            if (form.ClinicId > 0 && !await _context.Clinics.AnyAsync(c => c.Id == form.ClinicId))
            {
                ModelState.AddModelError("Form.ClinicId", "Seçilen poliklinik bulunamadı.");
            }

            if (form.Id == 0 && !string.IsNullOrWhiteSpace(form.UserName) &&
                await _context.Users.AnyAsync(u => u.UserName == form.UserName.Trim()))
            {
                ModelState.AddModelError("Form.UserName", "Bu kullanıcı adı zaten kullanılıyor.");
            }

            // Yaklaşan randevusu olan aktif doktor pasif yapılamaz: pasif doktor sisteme giremez
            // ve randevularını göremez, hastalar ise randevularını hâlâ onaylı görür.
            if (form.Id > 0 && !form.IsActive &&
                await _context.Doctors.AnyAsync(d => d.Id == form.Id && d.IsActive))
            {
                var count = await ActiveAppointments().CountAsync(a => a.DoctorId == form.Id);
                if (count > 0)
                {
                    ModelState.AddModelError(string.Empty, $"Bu doktorun {count} adet yaklaşan randevusu bulunduğu için doktor pasif yapılamaz. Randevuların tarihi geçtikten veya iptal edildikten sonra tekrar deneyin.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(nameof(Doctors), await BuildDoctorsPage(form));
            }

            if (form.Id == 0)
            {
                var user = new User
                {
                    FullName = form.FullName.Trim(),
                    UserName = form.UserName.Trim(),
                    Phone = form.Phone?.Trim(),
                    Email = form.Email?.Trim(),
                    Role = Roles.Doktor
                };
                user.PasswordHash = _passwordHasher.HashPassword(user, form.Password!);

                var newDoctor = new Doctor
                {
                    User = user,
                    ClinicId = form.ClinicId,
                    Title = string.IsNullOrWhiteSpace(form.Title) ? "Dr." : form.Title.Trim(),
                    IsActive = form.IsActive
                };
                _context.Doctors.Add(newDoctor);

                TempData["Success"] = $"{newDoctor.Title} {user.FullName} sisteme eklendi. Çalışma saatlerini tanımlamayı unutmayın.";
            }
            else
            {
                var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == form.Id);
                if (doctor == null || doctor.User == null)
                {
                    TempData["Error"] = "Doktor bulunamadı.";
                    return RedirectToAction(nameof(Doctors));
                }

                doctor.User.FullName = form.FullName.Trim();
                doctor.User.Phone = form.Phone?.Trim();
                doctor.User.Email = form.Email?.Trim();
                // Doktorun uzmanlık alanı (polikliniği) kayıttan sonra değiştirilemez;
                // randevular doktora bağlı olduğu için eski randevular yanlış poliklinikte görünürdü.
                doctor.Title = string.IsNullOrWhiteSpace(form.Title) ? "Dr." : form.Title.Trim();
                doctor.IsActive = form.IsActive;

                if (!string.IsNullOrWhiteSpace(form.Password))
                {
                    doctor.User.PasswordHash = _passwordHasher.HashPassword(doctor.User, form.Password);
                }

                TempData["Success"] = $"{doctor.Title} {doctor.User.FullName} bilgileri güncellendi.";
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Yeni kayıtta en olası sebep aynı kullanıcı adıdır; düzenlemede genel bir mesaj gösterilir.
                if (form.Id == 0)
                    ModelState.AddModelError("Form.UserName", "Bu kullanıcı adı zaten kullanılıyor.");
                else
                    ModelState.AddModelError(string.Empty, "Doktor bilgileri kaydedilemedi. Lütfen bilgileri kontrol edip tekrar deneyin.");
                TempData.Remove("Success");
                return View(nameof(Doctors), await BuildDoctorsPage(form));
            }

            return RedirectToAction(nameof(Doctors));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDoctor(int id)
        {
            var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == id);
            if (doctor == null)
            {
                TempData["Error"] = "Doktor bulunamadı.";
                return RedirectToAction(nameof(Doctors));
            }

            var name = $"{doctor.Title} {doctor.User?.FullName}";

            // Silme koruması 1: aktif randevusu olan doktor silinemez.
            if (await ActiveAppointments().AnyAsync(a => a.DoctorId == id))
            {
                TempData["Error"] = $"{name} adlı doktorun yaklaşan randevuları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Doctors));
            }

            // Silme koruması 2: geçmiş randevu kayıtları korunur (veritabanında Restrict kuralı).
            if (await _context.Appointments.AnyAsync(a => a.DoctorId == id))
            {
                TempData["Error"] = $"{name} adlı doktorun geçmiş randevu kayıtları bulunduğu için silinemez. Kayıtların korunması için doktoru pasif yapabilirsiniz.";
                return RedirectToAction(nameof(Doctors));
            }

            // Çalışma saatleri Cascade kuralı ile birlikte silinir; ardından kullanıcı hesabı silinir.
            // İki silme tek bir transaction içinde yapılır: biri başarısız olursa hiçbiri uygulanmaz.
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.Doctors.Remove(doctor);
                await _context.SaveChangesAsync();

                if (doctor.User != null)
                {
                    _context.Users.Remove(doctor.User);
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = $"{name} silinemedi. Doktora bağlı kayıtlar olabilir; isterseniz doktoru pasif yapabilirsiniz.";
                return RedirectToAction(nameof(Doctors));
            }

            TempData["Success"] = $"{name} sistemden silindi.";
            return RedirectToAction(nameof(Doctors));
        }

        private async Task<DoctorsPageViewModel> BuildDoctorsPage(DoctorFormViewModel form)
        {
            var today = DateTime.Today;
            var nowTime = DateTime.Now.TimeOfDay;
            var rows = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Clinic)
                .OrderBy(d => d.Clinic!.ClinicName).ThenBy(d => d.User!.FullName)
                .Select(d => new DoctorRow
                {
                    Doctor = d,
                    ScheduleCount = _context.DoctorSchedules.Count(s => s.DoctorId == d.Id),
                    ActiveAppointmentCount = _context.Appointments.Count(a =>
                        a.DoctorId == d.Id && a.Status == AppointmentStatus.Onaylandi &&
                        (a.AppointmentDate > today || (a.AppointmentDate == today && a.AppointmentTime > nowTime)))
                })
                .ToListAsync();

            var clinics = await _context.Clinics.OrderBy(c => c.ClinicName).ToListAsync();
            return new DoctorsPageViewModel { Form = form, Doctors = rows, Clinics = clinics };
        }

        // =====================================================================
        // ÇALIŞMA SAATLERİ  (/Admin/Schedules)
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Schedules(int? doctorId, int? editId, DayOfWeek? day)
        {
            // day: haftalık tablodaki "Ekle" bağlantısından gelir, formdaki günü önceden seçer.
            var form = new ScheduleFormViewModel { DoctorId = doctorId ?? 0, DayOfWeek = day ?? DayOfWeek.Monday };
            if (editId.HasValue)
            {
                var schedule = await _context.DoctorSchedules.FindAsync(editId.Value);
                if (schedule != null)
                {
                    form = new ScheduleFormViewModel
                    {
                        Id = schedule.Id,
                        DoctorId = schedule.DoctorId,
                        DayOfWeek = schedule.DayOfWeek,
                        StartTime = schedule.StartTime,
                        EndTime = schedule.EndTime,
                        SlotDurationMinutes = schedule.SlotDurationMinutes,
                        IsActive = schedule.IsActive
                    };
                }
            }

            return View(await BuildSchedulesPage(form, doctorId));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSchedule([Bind(Prefix = "Form")] ScheduleFormViewModel form, int? filterDoctorId)
        {
            if (form.DoctorId > 0 && !await _context.Doctors.AnyAsync(d => d.Id == form.DoctorId))
            {
                ModelState.AddModelError("Form.DoctorId", "Seçilen doktor bulunamadı.");
            }

            if (form.EndTime <= form.StartTime)
            {
                ModelState.AddModelError("Form.EndTime", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }
            else if ((form.EndTime - form.StartTime).TotalMinutes < form.SlotDurationMinutes)
            {
                ModelState.AddModelError("Form.EndTime", "Çalışma aralığı en az bir randevu süresi kadar olmalıdır.");
            }

            // Aynı doktorun aynı gün için çakışan bir çalışma aralığı olamaz.
            if (ModelState.IsValid)
            {
                var overlaps = await _context.DoctorSchedules.AnyAsync(s =>
                    s.Id != form.Id &&
                    s.DoctorId == form.DoctorId &&
                    s.DayOfWeek == form.DayOfWeek &&
                    s.StartTime < form.EndTime &&
                    form.StartTime < s.EndTime);

                if (overlaps)
                {
                    ModelState.AddModelError(string.Empty, "Bu doktorun seçilen gün için bu saatlerle çakışan bir çalışma tanımı zaten var.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(nameof(Schedules), await BuildSchedulesPage(form, filterDoctorId));
            }

            DoctorSchedule? schedule;
            if (form.Id == 0)
            {
                schedule = new DoctorSchedule();
                _context.DoctorSchedules.Add(schedule);
            }
            else
            {
                schedule = await _context.DoctorSchedules.FindAsync(form.Id);
                if (schedule == null)
                {
                    TempData["Error"] = "Çalışma tanımı bulunamadı.";
                    return RedirectToAction(nameof(Schedules), new { doctorId = filterDoctorId });
                }
            }

            schedule.DoctorId = form.DoctorId;
            schedule.DayOfWeek = form.DayOfWeek;
            schedule.StartTime = form.StartTime;
            schedule.EndTime = form.EndTime;
            schedule.SlotDurationMinutes = form.SlotDurationMinutes;
            schedule.IsActive = form.IsActive;

            await _context.SaveChangesAsync();
            TempData["Success"] = form.Id == 0 ? "Çalışma saati eklendi." : "Çalışma saati güncellendi.";
            return RedirectToAction(nameof(Schedules), new { doctorId = filterDoctorId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSchedule(int id, int? filterDoctorId)
        {
            var schedule = await _context.DoctorSchedules.FindAsync(id);
            if (schedule != null)
            {
                _context.DoctorSchedules.Remove(schedule);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Çalışma saati silindi. Daha önce alınmış randevular geçerliliğini korur.";
            }

            return RedirectToAction(nameof(Schedules), new { doctorId = filterDoctorId });
        }

        private async Task<SchedulesPageViewModel> BuildSchedulesPage(ScheduleFormViewModel form, int? filterDoctorId)
        {
            var query = _context.DoctorSchedules
                .Include(s => s.Doctor).ThenInclude(d => d!.User)
                .Include(s => s.Doctor).ThenInclude(d => d!.Clinic)
                .AsQueryable();

            if (filterDoctorId.HasValue)
            {
                query = query.Where(s => s.DoctorId == filterDoctorId.Value);
            }

            var schedules = await query.ToListAsync();

            // Haftayı Pazartesi'den başlatarak sırala (Pazar = 0 olduğu için en sona alınır).
            schedules = schedules
                .OrderBy(s => s.Doctor!.User!.FullName)
                .ThenBy(s => ((int)s.DayOfWeek + 6) % 7)
                .ThenBy(s => s.StartTime)
                .ToList();

            var doctors = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Clinic)
                .OrderBy(d => d.User!.FullName)
                .ToListAsync();

            return new SchedulesPageViewModel
            {
                Form = form,
                Schedules = schedules,
                Doctors = doctors,
                FilterDoctorId = filterDoctorId
            };
        }

        // =====================================================================
        // HASTALAR  (/Admin/Patients)
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Patients(string? search, int? editId)
        {
            PatientFormViewModel? form = null;
            if (editId.HasValue)
            {
                var patient = await _context.Users.FirstOrDefaultAsync(u => u.Id == editId.Value && u.Role == Roles.Hasta);
                if (patient != null)
                {
                    form = new PatientFormViewModel
                    {
                        Id = patient.Id,
                        FullName = patient.FullName,
                        UserName = patient.UserName,
                        Phone = patient.Phone,
                        Email = patient.Email
                    };
                }
            }

            return View(await BuildPatientsPage(form, search));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePatient([Bind(Prefix = "Form")] PatientFormViewModel form, string? search)
        {
            if (!ModelState.IsValid)
            {
                return View(nameof(Patients), await BuildPatientsPage(form, search));
            }

            var patient = await _context.Users.FirstOrDefaultAsync(u => u.Id == form.Id && u.Role == Roles.Hasta);
            if (patient == null)
            {
                TempData["Error"] = "Hasta bulunamadı.";
                return RedirectToAction(nameof(Patients), new { search });
            }

            patient.FullName = form.FullName.Trim();
            patient.Phone = form.Phone?.Trim();
            patient.Email = form.Email?.Trim();

            if (!string.IsNullOrWhiteSpace(form.NewPassword))
            {
                patient.PasswordHash = _passwordHasher.HashPassword(patient, form.NewPassword);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"{patient.FullName} adlı hastanın bilgileri güncellendi.";
            return RedirectToAction(nameof(Patients), new { search });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePatient(int id, string? search)
        {
            var patient = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == Roles.Hasta);
            if (patient == null)
            {
                TempData["Error"] = "Hasta bulunamadı.";
                return RedirectToAction(nameof(Patients), new { search });
            }

            if (await ActiveAppointments().AnyAsync(a => a.PatientId == id))
            {
                TempData["Error"] = $"{patient.FullName} adlı hastanın aktif randevuları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Patients), new { search });
            }

            if (await _context.Appointments.AnyAsync(a => a.PatientId == id))
            {
                TempData["Error"] = $"{patient.FullName} adlı hastanın geçmiş randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Patients), new { search });
            }

            _context.Users.Remove(patient);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"{patient.FullName} adlı hasta silinemedi. Hastaya bağlı kayıtlar olabilir.";
                return RedirectToAction(nameof(Patients), new { search });
            }
            TempData["Success"] = $"{patient.FullName} adlı hasta silindi.";
            return RedirectToAction(nameof(Patients), new { search });
        }

        private async Task<PatientsPageViewModel> BuildPatientsPage(PatientFormViewModel? form, string? search)
        {
            var today = DateTime.Today;
            var nowTime = DateTime.Now.TimeOfDay;
            var query = _context.Users.Where(u => u.Role == Roles.Hasta);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(u => u.FullName.Contains(term) || u.UserName.Contains(term) ||
                                         (u.Phone != null && u.Phone.Contains(term)));
            }

            var rows = await query
                .OrderBy(u => u.FullName)
                .Select(u => new PatientRow
                {
                    Patient = u,
                    TotalAppointments = _context.Appointments.Count(a => a.PatientId == u.Id),
                    ActiveAppointments = _context.Appointments.Count(a =>
                        a.PatientId == u.Id && a.Status == AppointmentStatus.Onaylandi &&
                        (a.AppointmentDate > today || (a.AppointmentDate == today && a.AppointmentTime > nowTime)))
                })
                .ToListAsync();

            return new PatientsPageViewModel { Form = form, Patients = rows, Search = search };
        }
    }
}
