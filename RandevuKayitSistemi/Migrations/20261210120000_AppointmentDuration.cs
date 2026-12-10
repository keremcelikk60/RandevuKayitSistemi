using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RandevuKayitSistemi.Data;

#nullable disable

namespace RandevuKayitSistemi.Migrations
{
    /// <summary>
    /// Randevulara süre (dakika) sütunu ekler. Çakışma kontrolü artık yalnızca aynı başlangıç saatine değil,
    /// saat aralıklarının kesişmesine göre yapılır (ör. 10:00-10:30 ile 10:15-10:30 çakışır).
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261210120000_AppointmentDuration")]
    public partial class AppointmentDuration : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DurationMinutes",
                table: "Appointments",
                type: "int",
                nullable: false,
                defaultValue: 30);

            // Mevcut randevuların süresi, doktorun o gün ve saati kapsayan çalışma tanımından alınır.
            // DATEDIFF(day, '19000107', tarih) % 7 -> 0 = Pazar ... 6 = Cumartesi (.NET DayOfWeek ile aynı).
            migrationBuilder.Sql(@"
UPDATE a SET a.DurationMinutes = s.SlotDurationMinutes
FROM Appointments a
JOIN DoctorSchedules s
  ON s.DoctorId = a.DoctorId
 AND s.DayOfWeek = DATEDIFF(day, '19000107', a.AppointmentDate) % 7
 AND a.AppointmentTime >= s.StartTime
 AND a.AppointmentTime < s.EndTime;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DurationMinutes",
                table: "Appointments");
        }
    }
}
