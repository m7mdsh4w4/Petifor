using Microsoft.AspNetCore.Mvc;

namespace Petifor.Controllers
{
    public class ServicesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
