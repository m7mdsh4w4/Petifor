using Microsoft.AspNetCore.Mvc;

namespace Petifor.Controllers
{
    public class PetsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
