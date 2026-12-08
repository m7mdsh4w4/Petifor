using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Petifor.Models;
using System.Diagnostics;

namespace Petifor.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [Authorize]
        public IActionResult Book()
        {
            return View();
        }
        public IActionResult Contact()
        {
            return View();
        }

        [Authorize(Roles ="Admin")]
        public IActionResult Admin()
        {
            return View();
        }
        [Authorize(Roles ="Customer")]
        public IActionResult Customer()
        {
            return View();
        }
        [Authorize(Roles ="Vet")]
        public IActionResult Vet()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
