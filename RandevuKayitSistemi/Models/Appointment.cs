using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RandevuKayitSistemi.Models
{
    public class Appointment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Hasta")]
        public int PatientId { get; set; }

        [ForeignKey("PatientId")]
        public User? Patient { get; set; }

        [Required(ErrorMessage = "Doktor seçimi zorunludur")]
        [Display(Name = "Doktor")]
        public int DoctorId { get; set; }

        [ForeignKey("DoctorId")]
        public Doctor? Doctor { get; set; }

        [Required(ErrorMessage = "Randevu tarihi zorunludur")]
        [DataType(DataType.Date)]
        [Column(TypeName = "date")]
        [Display(Name = "Randevu Tarihi")]
        public DateTime AppointmentDate { get; set; }

        [Required(ErrorMessage = "Randevu saati zorunludur")]
        [DataType(DataType.Time)]
        [Display(Name = "Randevu Saati")]
        public TimeSpan AppointmentTime { get; set; }

        // Randevunun süresi (dakika). Alındığı andaki çalışma saatinin randevu süresidir;
        // çakışma kontrolü saat aralığına (başlangıç + süre) göre yapılır.
        [Range(10, 120)]
        [Display(Name = "Süre (dk)")]
        public int DurationMinutes { get; set; } = 30;

        [Required]
        [StringLength(20)]
        [Display(Name = "Durum")]
        public string Status { get; set; } = "Onaylandı";

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
