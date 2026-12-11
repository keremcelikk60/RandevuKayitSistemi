using Microsoft.AspNetCore.Identity;
using RandevuKayitSistemi.Models;

namespace RandevuKayitSistemi.Data
{
    public class DbInitializer
    {
        public static void Seed(AppDbContext context, IPasswordHasher<User> passwordHasher)
        {
            SeedCore(context, passwordHasher);
            SeedDemoPatient(context, passwordHasher);
        }

        // Yönetici, poliklinikler, doktorlar ve çalışma saatleri
        private static void SeedCore(AppDbContext context, IPasswordHasher<User> passwordHasher)
        {
            // Veritabanında zaten kullanıcı varsa tekrar ekleme
            if (context.Users.Any())
            {
                return;
            }

            // 1) Yönetici hesabı (kullanıcı adı: admin, parola: Admin123!)
            var admin = new User
            {
                FullName = "Sistem Yöneticisi",
                UserName = "admin",
                Role = Roles.Yonetici
            };
            admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin123!");
            context.Users.Add(admin);

            // 2) Poliklinikler
            var kardiyoloji = new Clinic { HospitalName = "Merkez Hastanesi", ClinicName = "Kardiyoloji" };
            var dahiliye = new Clinic { HospitalName = "Merkez Hastanesi", ClinicName = "Dahiliye" };
            var goz = new Clinic { HospitalName = "Merkez Hastanesi", ClinicName = "Göz Hastalıkları" };
            context.Clinics.AddRange(kardiyoloji, dahiliye, goz);

            // 3) Doktorlar (hepsinin parolası: Doktor123!)
            var doktor1 = CreateDoctor(passwordHasher, "Ahmet Yılmaz", "ahmet.yilmaz", "Uzm. Dr.", kardiyoloji);
            var doktor2 = CreateDoctor(passwordHasher, "Ayşe Kaya", "ayse.kaya", "Uzm. Dr.", dahiliye);
            var doktor3 = CreateDoctor(passwordHasher, "Mehmet Demir", "mehmet.demir", "Op. Dr.", goz);
            context.Doctors.AddRange(doktor1, doktor2, doktor3);

            // 4) Çalışma saatleri
            AddSchedules(context, doktor1, DayOfWeek.Monday, DayOfWeek.Friday, 9, 17, 30);
            AddSchedules(context, doktor2, DayOfWeek.Monday, DayOfWeek.Thursday, 9, 16, 30);
            AddSchedules(context, doktor3, DayOfWeek.Tuesday, DayOfWeek.Friday, 10, 17, 15);

            // Hepsini tek seferde veritabanına kaydet
            context.SaveChanges();
        }

        // Örnek hasta ve randevular: sunumda hasta/doktor panellerinin (Geçmiş sekmeleri dahil) dolu görünmesi için.
        // Sistemde hiç hasta yoksa çalışır; tarihler uygulamanın ilk açıldığı güne göre hesaplanır.
        private static void SeedDemoPatient(AppDbContext context, IPasswordHasher<User> passwordHasher)
        {
            if (context.Users.Any(u => u.Role == Roles.Hasta))
            {
                return;
            }

            var patient = new User
            {
                FullName = "Test Hasta",
                UserName = "test.hasta",
                Phone = "05551112233",
                Role = Roles.Hasta
            };
            patient.PasswordHash = passwordHasher.HashPassword(patient, "Hasta123!");
            context.Users.Add(patient);
            context.SaveChanges();

            var doctors = context.Doctors.Where(d => d.User != null).Select(d => new { d.Id, d.User!.UserName }).ToList();
            var schedules = context.DoctorSchedules.Where(s => s.IsActive).ToList();

            void Add(string userName, int dayOffset, int direction, int hour, int minute, string status)
            {
                var doctor = doctors.FirstOrDefault(d => d.UserName == userName);
                if (doctor == null) return;

                // Doktorun çalıştığı en yakın günü bul (direction: -1 geçmişe, +1 geleceğe doğru)
                var workDays = schedules.Where(s => s.DoctorId == doctor.Id).Select(s => s.DayOfWeek).ToHashSet();
                if (workDays.Count == 0) return;
                var date = DateTime.Today.AddDays(dayOffset);
                while (!workDays.Contains(date.DayOfWeek))
                {
                    date = date.AddDays(direction);
                }

                context.Appointments.Add(new Appointment
                {
                    PatientId = patient.Id,
                    DoctorId = doctor.Id,
                    AppointmentDate = date,
                    AppointmentTime = new TimeSpan(hour, minute, 0),
                    DurationMinutes = schedules.FirstOrDefault(s => s.DoctorId == doctor.Id && s.DayOfWeek == date.DayOfWeek)?.SlotDurationMinutes ?? 30,
                    Status = status
                });
            }

            Add("ahmet.yilmaz", -3, -1, 10, 0, AppointmentStatus.Onaylandi);   // geçmiş
            Add("ayse.kaya", -10, -1, 14, 0, AppointmentStatus.Onaylandi);     // geçmiş
            Add("mehmet.demir", -5, -1, 11, 15, AppointmentStatus.IptalEdildi); // iptal edilmiş
            Add("ahmet.yilmaz", 1, 1, 10, 0, AppointmentStatus.Onaylandi);     // yaklaşan
            Add("ayse.kaya", 3, 1, 9, 30, AppointmentStatus.Onaylandi);        // yaklaşan

            context.SaveChanges();
        }

        private static Doctor CreateDoctor(IPasswordHasher<User> passwordHasher, string fullName,
            string userName, string title, Clinic clinic)
        {
            var user = new User
            {
                FullName = fullName,
                UserName = userName,
                Role = Roles.Doktor
            };
            user.PasswordHash = passwordHasher.HashPassword(user, "Doktor123!");

            return new Doctor
            {
                User = user,
                Clinic = clinic,
                Title = title
            };
        }

        private static void AddSchedules(AppDbContext context, Doctor doctor, DayOfWeek firstDay,
            DayOfWeek lastDay, int startHour, int endHour, int slotMinutes)
        {
            for (var day = firstDay; day <= lastDay; day++)
            {
                context.DoctorSchedules.Add(new DoctorSchedule
                {
                    Doctor = doctor,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(startHour, 0, 0),
                    EndTime = new TimeSpan(endHour, 0, 0),
                    SlotDurationMinutes = slotMinutes
                });
            }
        }
    }
}
