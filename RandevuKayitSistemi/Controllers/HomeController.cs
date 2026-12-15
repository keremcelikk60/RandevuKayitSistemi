using Microsoft.AspNetCore.Mvc;
using RandevuKayitSistemi.Models;
using System.Diagnostics;

namespace RandevuKayitSistemi.Controllers
{
    public class HomeController : Controller
    {
        // GET: /  (Ana Sayfa)
        public IActionResult Index()
        {
            return View();
        }

        // Beklenmeyen hatalarda kullanıcı dostu sayfa gösterilir.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
