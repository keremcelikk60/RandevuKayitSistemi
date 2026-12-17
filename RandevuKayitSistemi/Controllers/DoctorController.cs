using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RandevuKayitSistemi.Data;
using RandevuKayitSistemi.Helpers;
using RandevuKayitSistemi.Models;
using RandevuKayitSistemi.ViewModels;

namespace RandevuKayitSistemi.Controllers
{
    // Bu controller'daki tüm sayfalar yalnızca Doktor rolüne açıktır.
    [Authorize(Roles = Roles.Doktor)]
    public class DoctorController : Controller
    {
        private readonly AppDbContext _context;

        public DoctorController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index() => RedirectToAction(nameof(Schedule), new { view = "daily" });

        // GET: /Doctor/Schedule?view=daily  veya  /Doctor/Schedule?view=weekly  (getDoctorSchedule)
        [HttpGet]
        public async Task<IActionResult> Schedule(string? view, DateTime? date)
        {
            var userId = User.GetUserId();

            // Veri izolasyonu: doktor kaydı oturumdaki kullanıcıdan bulunur, URL'den doktor Id'si alınmaz.
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Clinic)
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return RedirectToAction("AccessDenied", "Auth");
            }

            // Yönetici doktoru pasif yaptıysa açık oturum da kapatılır.
            if (!doctor.IsActive)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = "Hesabınız yönetici tarafından pasif duruma alınmıştır. Lütfen hastane yönetimiyle iletişime geçin.";
                return RedirectToAction("Login", "Auth");
            }

            var today = DateTime.Today;
            var now = DateTime.Now;

            var model = new DoctorScheduleViewModel
            {
                View = view == "weekly" || view == "past" ? view : "daily",
                SelectedDate = date?.Date ?? today,
                DoctorName = $"{doctor.Title} {doctor.User?.FullName}",
                DoctorFullName = doctor.User?.FullName ?? string.Empty,
                ClinicName = doctor.Clinic?.ClinicName ?? string.Empty
            };

            // Yalnızca bu doktora ait ve onaylanmış randevular (iptal edilenler gösterilmez).
            var confirmed = _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.DoctorId == doctor.Id && a.Status == AppointmentStatus.Onaylandi);

            if (model.IsPast)
            {
                // Geçmiş randevular: bugünden önceki günler + bugünün saati geçmiş randevuları (en yeni üstte)
                var list = await confirmed
                    .Where(a => a.AppointmentDate <= today)
                    .OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentTime)
                    .ToListAsync();
                model.Appointments = list.Where(a => a.AppointmentDate + a.AppointmentTime <= now).ToList();
            }
            else
            {
                if (model.IsWeekly)
                {
                    // Haftalık görünüm her zaman bugünden başlar ve 7 gün ileriye bakar.
                    model.RangeStart = today;
                    model.RangeEnd = today.AddDays(6);
                }
                else
                {
                    model.RangeStart = model.SelectedDate;
                    model.RangeEnd = model.SelectedDate;
                }

                model.Appointments = await confirmed
                    .Where(a => a.AppointmentDate >= model.RangeStart && a.AppointmentDate <= model.RangeEnd)
                    .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                    .ToListAsync();

                // 7 günlük görünümde bugünün saati geçmiş randevuları gösterilmez (onlar "Geçmiş" sekmesindedir).
                if (model.IsWeekly)
                {
                    model.Appointments = model.Appointments.Where(a => a.AppointmentDate + a.AppointmentTime > now).ToList();
                }
            }

            // Özet kutuları için sayılar
            var lastWeekDay = today.AddDays(6);
            var fromToday = await confirmed
                .Where(a => a.AppointmentDate >= today)
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                .ToListAsync();

            model.TodayCount = fromToday.Count(a => a.AppointmentDate == today);
            model.Next7Count = fromToday.Count(a => a.AppointmentDate <= lastWeekDay && a.AppointmentDate + a.AppointmentTime > now);
            model.NextAppointment = fromToday.FirstOrDefault(a => a.AppointmentDate + a.AppointmentTime > now);
            model.PastCount = await confirmed.CountAsync(a => a.AppointmentDate < today) +
                              fromToday.Count(a => a.AppointmentDate == today && a.AppointmentDate + a.AppointmentTime <= now);

            return View(model);
        }
    }
}
