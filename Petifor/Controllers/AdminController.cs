using Microsoft.AspNetCore.Mvc;

namespace Petifor.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult Services()
        {
            return View();
        }
    }
}
