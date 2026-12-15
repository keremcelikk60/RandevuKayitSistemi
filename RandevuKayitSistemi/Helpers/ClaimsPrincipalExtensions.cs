using System.Security.Claims;

namespace RandevuKayitSistemi.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        // Oturum açmış kullanıcının veritabanındaki Id değerini cookie içindeki claim'den okur.
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : 0;
        }
    }
}
