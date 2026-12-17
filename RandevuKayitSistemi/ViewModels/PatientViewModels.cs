using RandevuKayitSistemi.Models;
using RandevuKayitSistemi.Services;

namespace RandevuKayitSistemi.ViewModels
{
    public class PatientDashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public List<Appointment> Upcoming { get; set; } = new();
        public int ActiveCount { get; set; }
        public int PastCount { get; set; }
        public int CancelledCount { get; set; }
    }

    // Randevularım sayfası: Yaklaşan / Geçmiş / İptal Edilenler sekmeleri
    public class PatientAppointmentsViewModel
    {
        public string Tab { get; set; } = "upcoming";   // "upcoming", "past" veya "cancelled"
        public List<Appointment> Upcoming { get; set; } = new();
        public List<Appointment> Past { get; set; } = new();
        public List<Appointment> Cancelled { get; set; } = new();

        public List<Appointment> Current => Tab switch
        {
            "past" => Past,
            "cancelled" => Cancelled,
            _ => Upcoming
        };
    }

    public class CreateAppointmentViewModel
    {
        public int? ClinicId { get; set; }
        public int? DoctorId { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;

        public List<Clinic> Clinics { get; set; } = new();
        public List<Doctor> Doctors { get; set; } = new();
        public Doctor? SelectedDoctor { get; set; }
        public List<DoctorSchedule> DoctorSchedules { get; set; } = new();
        public List<TimeSlot> Slots { get; set; } = new();

        // Poliklinikteki doktorların çalışma günleri (doktor kartlarında gösterilir)
        public Dictionary<int, List<DoctorSchedule>> SchedulesByDoctor { get; set; } = new();

        // En az bir aktif doktoru ve çalışma saati olan poliklinikler (diğerleri soluk ve seçilemez gösterilir)
        public HashSet<int> BookableClinicIds { get; set; } = new();

        // Hastanın poliklinik bazında yaklaşan (aktif) randevusu: aynı poliklinikten ikinci randevu alınamaz (MHRS ile aynı)
        public Dictionary<int, Appointment> UpcomingByClinic { get; set; } = new();

        // Seçilen poliklinikte zaten yaklaşan randevu varsa doktor/tarih/saat adımları yerine bilgi gösterilir
        public Appointment? ExistingInSelectedClinic =>
            ClinicId.HasValue && UpcomingByClinic.TryGetValue(ClinicId.Value, out var a) ? a : null;

        // Hangi adımdayız? 1 Poliklinik, 2 Doktor, 3-4 Tarih ve Saat
        public int CurrentStep => !ClinicId.HasValue ? 1 : SelectedDoctor == null ? 2 : 4;
        public Clinic? SelectedClinic => Clinics.FirstOrDefault(c => c.Id == ClinicId);
    }
}
