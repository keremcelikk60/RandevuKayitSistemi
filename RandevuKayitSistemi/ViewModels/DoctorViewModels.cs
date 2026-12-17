using RandevuKayitSistemi.Models;

namespace RandevuKayitSistemi.ViewModels
{
    public class DoctorScheduleViewModel
    {
        // "daily" (seçilen gün), "weekly" (bugünden itibaren 7 gün) veya "past" (geçmiş randevular)
        public string View { get; set; } = "daily";
        public DateTime SelectedDate { get; set; } = DateTime.Today;
        public DateTime RangeStart { get; set; }
        public DateTime RangeEnd { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string DoctorFullName { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public List<Appointment> Appointments { get; set; } = new();

        // Üstteki özet kutuları
        public int TodayCount { get; set; }
        public int Next7Count { get; set; }
        public int PastCount { get; set; }
        public Appointment? NextAppointment { get; set; }

        public bool IsWeekly => View == "weekly";
        public bool IsPast => View == "past";
        public bool IsDaily => View == "daily";
    }
}
