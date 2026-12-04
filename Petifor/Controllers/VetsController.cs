using Microsoft.AspNetCore.Mvc;

namespace Petifor.Controllers
{
    public class VetsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
