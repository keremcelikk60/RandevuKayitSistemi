using RandevuKayitSistemi.Models;

namespace RandevuKayitSistemi.Helpers
{
    // Ekranlarda kullanılan Türkçe gün adları ve durum etiketleri.
    public static class DisplayHelper
    {
        public static string DayName(DayOfWeek day) => day switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            _ => "Pazar"
        };

        // Kısa gün adı (tarih kutucukları için): Pzt, Sal, ...
        public static string DayShort(DayOfWeek day) => day switch
        {
            DayOfWeek.Monday => "Pzt",
            DayOfWeek.Tuesday => "Sal",
            DayOfWeek.Wednesday => "Çar",
            DayOfWeek.Thursday => "Per",
            DayOfWeek.Friday => "Cum",
            DayOfWeek.Saturday => "Cmt",
            _ => "Paz"
        };

        // Kısa ay adı (takvim yaprağı görünümü için): Oca, Şub, ...
        public static string MonthShort(DateTime date)
        {
            string[] months = { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
            return months[date.Month - 1];
        }

        // Ad soyadın baş harfleri (avatar dairesi için): "Ahmet Yılmaz" -> "AY"
        public static string Initials(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "?";
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var first = parts[0][0];
            var last = parts.Length > 1 ? parts[^1][0].ToString() : string.Empty;
            return (first + last).ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        }

        // Haftayı Pazartesi'den başlatarak gün listesini döndürür (açılır listeler için).
        public static IEnumerable<DayOfWeek> WeekDays()
        {
            return new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
            };
        }

        // Durum rozetinin rengi; metin her zaman ayrıca yazılır (sadece renge güvenilmez).
        public static string StatusBadgeClass(string status) => status switch
        {
            AppointmentStatus.Onaylandi => "badge-status badge-approved",
            AppointmentStatus.IptalEdildi => "badge-status badge-cancelled",
            _ => "badge-status badge-neutral"
        };

        // Bir çalışma aralığından kaç randevu saati üretileceği (SlotService ile aynı kural).
        public static int SlotCount(TimeSpan start, TimeSpan end, int minutes)
        {
            if (minutes <= 0 || end <= start) return 0;
            return (int)((end - start).TotalMinutes / minutes);
        }

        public static string FormatTime(TimeSpan time) => time.ToString(@"hh\:mm");

        public static string FormatDate(DateTime date) => date.ToString("dd.MM.yyyy");
    }
}
