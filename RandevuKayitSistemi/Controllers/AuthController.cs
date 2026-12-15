using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RandevuKayitSistemi.Data;
using RandevuKayitSistemi.Models;
using RandevuKayitSistemi.ViewModels;

namespace RandevuKayitSistemi.Controllers
{
    public class AuthController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AuthController(AppDbContext context, IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // GET: /Auth/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToPanel(User.FindFirstValue(ClaimTypes.Role));
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        // POST: /Auth/Login  (loginUser)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userName = model.UserName.Trim();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == userName);

            // Kullanıcı yoksa veya parola hash'i eşleşmiyorsa aynı genel mesaj gösterilir.
            if (user == null ||
                _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Kullanıcı adı veya parola hatalı.");
                return View(model);
            }

            // Pasif yapılmış doktor hesapları giriş yapamaz.
            if (user.Role == Roles.Doktor)
            {
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
                if (doctor == null || !doctor.IsActive)
                {
                    ModelState.AddModelError(string.Empty, "Hesabınız şu anda pasif durumdadır. Lütfen hastane yönetimiyle iletişime geçin.");
                    return View(model);
                }
            }

            await SignInAsync(user);

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return RedirectToPanel(user.Role);
        }

        // GET: /Auth/Register  (sadece hastalar kayıt olabilir)
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToPanel(User.FindFirstValue(ClaimTypes.Role));
            }

            return View(new RegisterViewModel());
        }

        // POST: /Auth/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userName = model.UserName.Trim();
            if (await _context.Users.AnyAsync(u => u.UserName == userName))
            {
                ModelState.AddModelError(nameof(model.UserName), "Bu kullanıcı adı zaten kullanılıyor. Lütfen farklı bir kullanıcı adı seçin.");
                return View(model);
            }

            var user = new User
            {
                FullName = model.FullName.Trim(),
                UserName = userName,
                Phone = model.Phone?.Trim(),
                Email = model.Email?.Trim(),
                Role = Roles.Hasta // Dışarıdan kayıt olan herkes hastadır.
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

            _context.Users.Add(user);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Aynı anda aynı kullanıcı adıyla kayıt olunursa benzersiz index devreye girer.
                ModelState.AddModelError(nameof(model.UserName), "Bu kullanıcı adı zaten kullanılıyor. Lütfen farklı bir kullanıcı adı seçin.");
                return View(model);
            }

            await SignInAsync(user);
            TempData["Success"] = "Kaydınız başarıyla oluşturuldu. Hoş geldiniz!";
            return RedirectToAction("Dashboard", "Patient");
        }

        // POST: /Auth/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "Oturumunuz güvenli şekilde kapatıldı.";
            return RedirectToAction("Index", "Home");
        }

        // GET: /Auth/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Kullanıcı bilgilerini claim olarak şifreli cookie'ye yazar.
        private async Task SignInAsync(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim("UserName", user.UserName),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        }

        // Rolüne göre kullanıcıyı kendi paneline yönlendirir.
        private IActionResult RedirectToPanel(string? role)
        {
            return role switch
            {
                Roles.Yonetici => RedirectToAction("Clinics", "Admin"),
                Roles.Doktor => RedirectToAction("Schedule", "Doctor", new { view = "daily" }),
                Roles.Hasta => RedirectToAction("Dashboard", "Patient"),
                _ => RedirectToAction("Index", "Home")
            };
        }
    }
}
