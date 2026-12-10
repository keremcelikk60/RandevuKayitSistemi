namespace RandevuKayitSistemi.Models
{
    // Rol adları tek yerde tutulur; yazım hatası riskini ortadan kaldırır.
    public static class Roles
    {
        public const string Hasta = "Hasta";
        public const string Doktor = "Doktor";
        public const string Yonetici = "Yonetici";
    }

    // Randevu durumları (Filtered Unique Index filtresi "Onaylandı" değerine bağlıdır).
    public static class AppointmentStatus
    {
        public const string Onaylandi = "Onaylandı";
        public const string IptalEdildi = "İptal Edildi";
    }
}
