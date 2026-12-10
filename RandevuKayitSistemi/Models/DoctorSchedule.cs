using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RandevuKayitSistemi.Models
{
    public class DoctorSchedule
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Doktor seçimi zorunludur")]
        [Display(Name = "Doktor")]
        public int DoctorId { get; set; }

        [ForeignKey("DoctorId")]
        public Doctor? Doctor { get; set; }

        [Required(ErrorMessage = "Çalışma günü seçimi zorunludur")]
        [Display(Name = "Çalışma Günü")]
        public DayOfWeek DayOfWeek { get; set; }

        [Required(ErrorMessage = "Başlangıç saati zorunludur")]
        [DataType(DataType.Time)]
        [Display(Name = "Başlangıç Saati")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "Bitiş saati zorunludur")]
        [DataType(DataType.Time)]
        [Display(Name = "Bitiş Saati")]
        public TimeSpan EndTime { get; set; }

        [Range(10, 120, ErrorMessage = "Randevu süresi 10 ile 120 dakika arasında olmalıdır")]
        [Display(Name = "Randevu Süresi (dk)")]
        public int SlotDurationMinutes { get; set; } = 30;

        [Display(Name = "Aktif mi?")]
        public bool IsActive { get; set; } = true;
    }
}
