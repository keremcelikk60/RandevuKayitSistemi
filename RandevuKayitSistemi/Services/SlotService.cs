using Microsoft.EntityFrameworkCore;
using RandevuKayitSistemi.Data;
using RandevuKayitSistemi.Models;

namespace RandevuKayitSistemi.Services
{
    public enum SlotState
    {
        Uygun,          // Randevu alınabilir
        Dolu,           // Doktorun bu saatte onaylı randevusu var
        RandevunuzVar   // Hastanın bu saatte başka bir onaylı randevusu var
    }

    public class TimeSlot
    {
        public TimeSpan Time { get; set; }
        public int DurationMinutes { get; set; }
        public SlotState State { get; set; }
        public TimeSpan End => Time + TimeSpan.FromMinutes(DurationMinutes);
    }

    // Bir randevunun kapladığı saat aralığı [Başlangıç, Bitiş)
    public readonly record struct TimeRange(TimeSpan Start, TimeSpan End)
    {
        // İki aralık kesişiyor mu? (10:00-10:30 ile 10:15-10:30 kesişir; 10:00-10:30 ile 10:30-11:00 kesişmez)
        public bool Overlaps(TimeSpan start, TimeSpan end) => Start < end && start < End;
    }

    // Doktorun çalışma saatlerine göre randevu saat dilimlerini otomatik üretir.
    public class SlotService
    {
        private readonly AppDbContext _context;

        public SlotService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<TimeSlot>> GetSlotsAsync(int doctorId, DateTime date, int? patientId = null)
        {
            var day = date.Date;

            // Doktorun o güne ait aktif çalışma tanımları
            var schedules = await _context.DoctorSchedules
                .Where(s => s.DoctorId == doctorId && s.IsActive && s.DayOfWeek == day.DayOfWeek)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            // Doktorun o gün dolu olan saat aralıkları (yalnızca onaylı randevular; iptal edilenler boşa çıkar)
            var doctorBusy = await GetBusyRangesAsync(a => a.DoctorId == doctorId, day);

            // Hastanın o gün (tüm doktorlardaki) onaylı randevu aralıkları
            var patientBusy = patientId.HasValue
                ? await GetBusyRangesAsync(a => a.PatientId == patientId.Value, day)
                : new List<TimeRange>();

            var now = DateTime.Now;
            var slots = new List<TimeSlot>();

            foreach (var schedule in schedules)
            {
                var step = TimeSpan.FromMinutes(schedule.SlotDurationMinutes);

                // Başlangıçtan itibaren, bitiş saatine sığan her periyot bir slot olur.
                for (var time = schedule.StartTime; time + step <= schedule.EndTime; time += step)
                {
                    // Geçmiş saatler hiç listelenmez.
                    if (day + time <= now)
                    {
                        continue;
                    }

                    if (slots.Any(s => s.Time == time))
                    {
                        continue;
                    }

                    // Slot, doktorun veya hastanın mevcut bir randevusuyla zaman olarak kesişiyorsa alınamaz.
                    var end = time + step;
                    var state = SlotState.Uygun;
                    if (doctorBusy.Any(r => r.Overlaps(time, end)))
                    {
                        state = SlotState.Dolu;
                    }
                    else if (patientBusy.Any(r => r.Overlaps(time, end)))
                    {
                        state = SlotState.RandevunuzVar;
                    }

                    slots.Add(new TimeSlot { Time = time, DurationMinutes = schedule.SlotDurationMinutes, State = state });
                }
            }

            return slots.OrderBy(s => s.Time).ToList();
        }

        // Verilen koşula uyan, o güne ait onaylı randevuların kapladığı saat aralıkları.
        public async Task<List<TimeRange>> GetBusyRangesAsync(System.Linq.Expressions.Expression<Func<Appointment, bool>> filter, DateTime day)
        {
            var list = await _context.Appointments
                .Where(a => a.AppointmentDate == day.Date && a.Status == AppointmentStatus.Onaylandi)
                .Where(filter)
                .Select(a => new { a.AppointmentTime, a.DurationMinutes })
                .ToListAsync();

            return list.Select(a => new TimeRange(a.AppointmentTime, a.AppointmentTime + TimeSpan.FromMinutes(a.DurationMinutes))).ToList();
        }
    }
}
