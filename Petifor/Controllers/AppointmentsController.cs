using Microsoft.AspNetCore.Mvc;

namespace Petifor.Controllers
{
    public class AppointmentsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
