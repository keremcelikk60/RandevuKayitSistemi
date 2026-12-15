using System.ComponentModel.DataAnnotations;

namespace RandevuKayitSistemi.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Kullanıcı adı zorunludur")]
        [Display(Name = "Kullanıcı Adı")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parola zorunludur")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string Password { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Ad soyad zorunludur")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir")]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adı zorunludur")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Kullanıcı adı 3 ile 50 karakter arasında olmalıdır")]
        [RegularExpression(@"^[a-zA-Z0-9._]+$", ErrorMessage = "Kullanıcı adında yalnızca harf, rakam, nokta ve alt çizgi kullanılabilir")]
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

        [Required(ErrorMessage = "Parola zorunludur")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az 6 karakter olmalıdır")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parola tekrarı zorunludur")]
        [Compare(nameof(Password), ErrorMessage = "Parolalar birbiriyle aynı değil")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola (Tekrar)")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
