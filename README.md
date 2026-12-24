# RandevuKayitSistemi

Hastane Randevu Kayıt Sistemi (.NET & MSSQL). Sivas Cumhuriyet Üniversitesi, Bilgisayar Mühendisliği, İnternet Programlama dersi projesi.

## Teknolojiler
- ASP.NET Core MVC (.NET 10), C#
- Microsoft SQL Server (SQL Server Express) + Entity Framework Core 10 (Code-First)
- Razor Views, HTML5, CSS3, Bootstrap 5 (responsive), JavaScript
- Cookie Authentication + rol bazlı yetkilendirme (`[Authorize(Roles = ...)]`)

## Kurulum ve Çalıştırma
1. SQL Server Express (`.\SQLEXPRESS`) kurulu ve çalışır durumda olmalıdır. Bağlantı cümlesi `RandevuKayitSistemi/appsettings.json` içindeki `DefaultConnection` alanındadır.
2. `RandevuKayitSistemi/RandevuKayitSistemi.slnx` dosyasını Visual Studio ile açın.
3. Uygulamayı çalıştırın (F5). İlk açılışta:
   - Veritabanı (`RandevuKayitSistemiDb`) ve tablolar migration ile otomatik oluşturulur.
   - Hazır başlangıç verileri (Seed Data) otomatik yüklenir.

## Demo Hesapları (Seed Data)
| Rol | Kullanıcı Adı | Parola |
|---|---|---|
| Yönetici | `admin` | `Admin123!` |
| Doktor (Kardiyoloji) | `ahmet.yilmaz` | `Doktor123!` |
| Doktor (Dahiliye) | `ayse.kaya` | `Doktor123!` |
| Doktor (Göz Hastalıkları) | `mehmet.demir` | `Doktor123!` |
| Hasta (örnek geçmiş ve yaklaşan randevularıyla) | `test.hasta` | `Hasta123!` |

> Bu parolalar yalnızca demo ve test amaçlıdır. Veritabanında düz metin olarak değil, hash'lenmiş halde (PBKDF2 + salt) saklanır. Yeni hastalar `/Auth/Register` sayfasından kayıt olabilir.

## Rotalar
- Genel: `/`, `/Auth/Login`, `/Auth/Register`
- Hasta: `/Patient/Dashboard`, `/Patient/CreateAppointment`, `/Patient/MyAppointments` (`?tab=upcoming`, `past`, `cancelled`)
- Doktor: `/Doctor/Schedule?view=daily` (seçilen gün), `/Doctor/Schedule?view=weekly` (bugünden itibaren 7 gün), `/Doctor/Schedule?view=past` (geçmiş randevular)
- Yönetici: `/Admin/Clinics`, `/Admin/Doctors`, `/Admin/Schedules`, `/Admin/Patients`
- API: `/api/clinics`

## API (JSON)
Poliklinikler, sayfalardan ayrı olarak JSON veren bir REST API ile de yönetilebilir. API, site ile aynı veritabanını ve aynı giriş sistemini kullanır.

| Metot | Adres | Ne yapar? | Kim kullanabilir? | Başarılı cevap |
|---|---|---|---|---|
| GET | `/api/clinics` | Poliklinikleri listeler (pasifleri yalnızca yönetici görür) | Herkes | 200 |
| GET | `/api/clinics/{id}` | Tek bir polikliniği getirir | Herkes | 200 |
| POST | `/api/clinics` | Yeni poliklinik ekler | Yönetici | 201 |
| PUT | `/api/clinics/{id}` | Polikliniği günceller | Yönetici | 200 |
| DELETE | `/api/clinics/{id}` | Polikliniği siler | Yönetici | 204 |

POST ve PUT için gönderilecek örnek veri (`Content-Type: application/json`):

```json
{
  "hospitalName": "Merkez Hastanesi",
  "clinicName": "Ortopedi",
  "description": "Kemik ve eklem hastalıkları",
  "isActive": true
}
```

Hata kodları: `400` bilgi eksik veya hatalı, `401` giriş yapılmamış, `403` yetki yok, `404` poliklinik bulunamadı, `409` iş kuralı engelledi (bağlı doktoru olan poliklinik silinemez, yaklaşan randevusu olan poliklinik pasif yapılamaz).

## Temel İş Kuralları
- **Çift yönlü çakışma kontrolü:** Aynı doktor veya aynı hasta, aynı tarih ve saatte ikinci onaylı randevuyu alamaz. Kontrol hem backend kodunda hem de veritabanında `Status = 'Onaylandı'` filtreli iki benzersiz index (Filtered Unique Index) ile yapılır.
- **Saat aralığı çakışması:** Her randevu süresiyle (dakika) kaydedilir; farklı randevu süreli doktorlarda da kesişen saatler (ör. 10:00–10:30 ile 10:15) alınamaz.
- **Poliklinik başına tek yaklaşan randevu:** Hasta bir poliklinikte yaklaşan randevusu varken aynı poliklinikten (aynı veya farklı doktor) ikinci randevu alamaz; saati geçince veya iptal edince alabilir (MHRS'deki uygulamayla aynı).
- **Randevu aralığı:** En fazla 60 gün sonrasına randevu alınabilir; randevu süresi en az 10 dakikadır.
- **Pasif yapma/silme koruması:** Yaklaşan randevusu olan doktor veya poliklinik silinemez ve pasif yapılamaz. Doktorun polikliniği kayıttan sonra değiştirilemez.
- **Otomatik slot:** Saat dilimleri, yöneticinin tanımladığı çalışma gün/saatleri ve periyoda göre üretilir. Geçmiş tarih ve saatlere randevu alınamaz.
- **İptal:** Hasta yalnızca kendi ileri tarihli aktif randevusunu, onay penceresinden sonra iptal edebilir. Durum "İptal Edildi" olur ve o saat anında tekrar randevuya açılır.
- **Silme koruması:** Aktif randevusu olan doktor veya poliklinik silinemez (backend kontrolü + veritabanında `Restrict` kuralı).
- **Veri izolasyonu:** Doktor yalnızca kendi onaylı randevularını, hasta yalnızca kendi randevularını görür.
