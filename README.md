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
