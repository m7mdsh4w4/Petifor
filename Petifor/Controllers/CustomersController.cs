using Microsoft.AspNetCore.Mvc;

namespace Petifor.Controllers
{
    public class CustomersController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
