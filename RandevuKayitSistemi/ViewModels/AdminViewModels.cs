using System.ComponentModel.DataAnnotations;
using RandevuKayitSistemi.Models;

namespace RandevuKayitSistemi.ViewModels
{
    // ---------- Poliklinikler ----------
    public class ClinicRow
    {
        public Clinic Clinic { get; set; } = null!;
        public int DoctorCount { get; set; }
        public int ActiveAppointmentCount { get; set; }
    }

    public class ClinicsPageViewModel
    {
        public Clinic Form { get; set; } = new();
        public List<ClinicRow> Clinics { get; set; } = new();
    }

    // ---------- Doktorlar ----------
    public class DoctorFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir")]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adı zorunludur")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Kullanıcı adı 3 ile 50 karakter arasında olmalıdır")]
        [RegularExpression(@"^[a-zA-Z0-9._]+$", ErrorMessage = "Kullanıcı adında yalnızca harf, rakam, nokta ve alt çizgi kullanılabilir")]
        [Display(Name = "Kullanıcı Adı")]
        public string UserName { get; set; } = string.Empty;

        [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az 6 karakter olmalıdır")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string? Password { get; set; }

        // Türkiye numarası: 0 ile başlayan 11 rakam (ör. 05XX XXX XX XX boşluksuz)
        [RegularExpression(@"^0\d{10}$", ErrorMessage = "Telefon numarası 0 ile başlayan 11 haneli olmalıdır (ör. 05321234567).")]
        [Display(Name = "Telefon")]
        public string? Phone { get; set; }

        [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Poliklinik seçimi zorunludur")]
        [Display(Name = "Poliklinik")]
        public int ClinicId { get; set; }

        [StringLength(50, ErrorMessage = "Ünvan en fazla 50 karakter olabilir")]
        [Display(Name = "Ünvan")]
        public string Title { get; set; } = "Dr.";

        [Display(Name = "Aktif mi?")]
        public bool IsActive { get; set; } = true;
    }

    public class DoctorRow
    {
        public Doctor Doctor { get; set; } = null!;
        public int ScheduleCount { get; set; }
        public int ActiveAppointmentCount { get; set; }
    }

    public class DoctorsPageViewModel
    {
        public DoctorFormViewModel Form { get; set; } = new();
        public List<DoctorRow> Doctors { get; set; } = new();
        public List<Clinic> Clinics { get; set; } = new();
    }

    // ---------- Çalışma saatleri ----------
    public class ScheduleFormViewModel
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Doktor seçimi zorunludur")]
        [Display(Name = "Doktor")]
        public int DoctorId { get; set; }

        [Display(Name = "Çalışma Günü")]
        public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

        [Required(ErrorMessage = "Başlangıç saati zorunludur")]
        [DataType(DataType.Time)]
        [Display(Name = "Başlangıç Saati")]
        public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);

        [Required(ErrorMessage = "Bitiş saati zorunludur")]
        [DataType(DataType.Time)]
        [Display(Name = "Bitiş Saati")]
        public TimeSpan EndTime { get; set; } = new TimeSpan(17, 0, 0);

        // Sağlık Bakanlığı: MHRS'de randevu aralığı 10 dakikadan kısa olamaz.
        [Range(10, 120, ErrorMessage = "Randevu süresi 10 ile 120 dakika arasında olmalıdır")]
        [Display(Name = "Randevu Süresi (dk)")]
        public int SlotDurationMinutes { get; set; } = 30;

        [Display(Name = "Aktif mi?")]
        public bool IsActive { get; set; } = true;
    }

    public class SchedulesPageViewModel
    {
        public ScheduleFormViewModel Form { get; set; } = new();
        public List<DoctorSchedule> Schedules { get; set; } = new();
        public List<Doctor> Doctors { get; set; } = new();
        public int? FilterDoctorId { get; set; }
    }

    // ---------- Hastalar ----------
    public class PatientFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir")]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Kullanıcı Adı")]
        public string UserName { get; set; } = string.Empty;

        // Türkiye numarası: 0 ile başlayan 11 rakam (ör. 05XX XXX XX XX boşluksuz)
        [RegularExpression(@"^0\d{10}$", ErrorMessage = "Telefon numarası 0 ile başlayan 11 haneli olmalıdır (ör. 05321234567).")]
        [Display(Name = "Telefon")]
        public string? Phone { get; set; }

        [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az 6 karakter olmalıdır")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Parola (isteğe bağlı)")]
        public string? NewPassword { get; set; }
    }

    public class PatientRow
    {
        public User Patient { get; set; } = null!;
        public int TotalAppointments { get; set; }
        public int ActiveAppointments { get; set; }
    }

    public class PatientsPageViewModel
    {
        public PatientFormViewModel? Form { get; set; }
        public List<PatientRow> Patients { get; set; } = new();
        public string? Search { get; set; }
    }
}
