using Microsoft.AspNetCore.Mvc;

namespace Petifor.Controllers
{
    public class VaccineRecordsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
