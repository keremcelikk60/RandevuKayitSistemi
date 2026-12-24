using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RandevuKayitSistemi.Data;
using RandevuKayitSistemi.Models;

namespace RandevuKayitSistemi.Controllers
{
    // SUNUM-39: POLİKLİNİK API'Sİ (JSON)
    // Diğer controller'lar hazır sayfa (HTML) gönderir, bu controller sadece veri (JSON) gönderir.
    // Aynı adrese farklı istek türleriyle farklı işler yaptırılır:
    // GET = listele, POST = ekle, PUT = güncelle, DELETE = sil.
    // Site ile aynı veritabanını kullanır. ApiController: form kurallarına uymayan veriyi otomatik 400 ile reddeder.
    [ApiController]
    [Route("api/clinics")]
    public class ClinicsApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ClinicsApiController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /api/clinics
        // Listeyi herkes görebilir. Pasif poliklinikleri sadece yönetici görür.
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var clinics = await VisibleClinics().OrderBy(c => c.ClinicName).ToListAsync();
            return Ok(clinics);
        }

        // GET: /api/clinics/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var clinic = await VisibleClinics().FirstOrDefaultAsync(c => c.Id == id);
            return clinic == null ? ClinicNotFound() : Ok(clinic);
        }

        // SUNUM-40: API'DE YETKİ VE CEVAP KODLARI
        // Ekleme, güncelleme ve silmeyi sadece yönetici yapabilir (Authorize satırı).
        // Sunucu sonucu bir sayıyla bildirir: 200 = tamam, 201 = eklendi, 204 = silindi, 400 = bilgi hatalı,
        // 401 = giriş yapılmamış, 403 = yetkisi yok, 404 = kayıt yok, 409 = kural engelledi (yaklaşan randevu var gibi).
        // POST: /api/clinics
        [HttpPost]
        [Authorize(Roles = Roles.Yonetici)]
        public async Task<IActionResult> Create(ClinicRequest request)
        {
            var clinic = new Clinic();
            Apply(request, clinic);

            _context.Clinics.Add(clinic);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = clinic.Id }, clinic);
        }

        // PUT: /api/clinics/1
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Yonetici)]
        public async Task<IActionResult> Update(int id, ClinicRequest request)
        {
            var clinic = await _context.Clinics.FindAsync(id);
            if (clinic == null)
            {
                return ClinicNotFound();
            }

            // Yönetici panelindeki kuralın aynısı: yaklaşan randevusu olan poliklinik pasif yapılamaz.
            if (clinic.IsActive && !request.IsActive && await HasUpcomingAppointments(id))
            {
                return Conflict(new { message = "Yaklaşan randevusu olan poliklinik pasif yapılamaz." });
            }

            Apply(request, clinic);
            await _context.SaveChangesAsync();
            return Ok(clinic);
        }

        // DELETE: /api/clinics/1
        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Yonetici)]
        public async Task<IActionResult> Delete(int id)
        {
            var clinic = await _context.Clinics.FindAsync(id);
            if (clinic == null)
            {
                return ClinicNotFound();
            }

            // Randevular doktora bağlı olduğu için, doktoru olmayan poliklinikte randevu da olamaz.
            if (await _context.Doctors.AnyAsync(d => d.ClinicId == id))
            {
                return Conflict(new { message = "Bağlı doktoru olan poliklinik silinemez." });
            }

            _context.Clinics.Remove(clinic);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Tam o anda polikliniğe doktor eklenirse veritabanındaki Restrict kuralı silmeyi engeller.
                return Conflict(new { message = "Poliklinik silinemedi, bağlı kayıtlar olabilir." });
            }

            return NoContent();
        }

        private IQueryable<Clinic> VisibleClinics()
        {
            var clinics = _context.Clinics.AsNoTracking();
            return User.IsInRole(Roles.Yonetici) ? clinics : clinics.Where(c => c.IsActive);
        }

        private IActionResult ClinicNotFound() => NotFound(new { message = "Poliklinik bulunamadı." });

        private Task<bool> HasUpcomingAppointments(int clinicId)
        {
            var today = DateTime.Today;
            var nowTime = DateTime.Now.TimeOfDay;
            return _context.Appointments.AnyAsync(a =>
                a.Doctor!.ClinicId == clinicId && a.Status == AppointmentStatus.Onaylandi &&
                (a.AppointmentDate > today || (a.AppointmentDate == today && a.AppointmentTime > nowTime)));
        }

        private static void Apply(ClinicRequest request, Clinic clinic)
        {
            clinic.HospitalName = request.HospitalName.Trim();
            clinic.ClinicName = request.ClinicName.Trim();
            clinic.Description = request.Description?.Trim();
            clinic.IsActive = request.IsActive;
        }
    }

    // Ekleme ve güncellemede gönderilecek bilgiler. Id burada yok, onu veritabanı verir.
    public class ClinicRequest
    {
        [Required(ErrorMessage = "Hastane adı zorunludur")]
        [StringLength(150, ErrorMessage = "Hastane adı en fazla 150 karakter olabilir")]
        public string HospitalName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Poliklinik adı zorunludur")]
        [StringLength(100, ErrorMessage = "Poliklinik adı en fazla 100 karakter olabilir")]
        public string ClinicName { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Açıklama en fazla 300 karakter olabilir")]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
