using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;
using Petifor.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace Petifor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            ViewBag.CustomerCount = await _context.Customers.CountAsync();
            ViewBag.PetCount = await _context.Pets.CountAsync();
            ViewBag.VetCount = await _context.Vets.CountAsync();
            ViewBag.PendingCount = await _context.Appointments
                .CountAsync(a => a.Status == AppointmentStatus.Pending);

            var todays = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Customer)
                .Include(a => a.Service)
                .Include(a => a.Vet)
                .Where(a => a.Date == today &&
                            a.Status != AppointmentStatus.Rejected &&
                            a.Status != AppointmentStatus.Cancelled)
                .OrderBy(a => a.StartingHour)
                .ToListAsync();

            return View(todays);
        }
        //-------------------------------------------------------------------------------------------------------------------------
        public async Task<IActionResult> Services()
        {
            var services = await _context.Services.OrderBy(s => s.Name).ToListAsync();
            return View(services);
        }
        //-------------------------------------------------------------------------------------------------------------------------
        public async Task<IActionResult> Vets()
        {
            var vets = await _context.Vets.OrderBy(v => v.Name).ToListAsync();
            return View(vets);
        }
        //-------------------------------------------------------------------------------------------------------------------------
        public async Task<IActionResult> Clinic()
        {
            var clinic = await _context.Clinics.FirstOrDefaultAsync();

            if (clinic == null)
            {
                clinic = new Clinic
                {
                    Name = "Petifor Clinic",
                    StartingHour = new TimeOnly(9, 0),
                    FinishingHour = new TimeOnly(17, 0)
                };
                _context.Clinics.Add(clinic);
                await _context.SaveChangesAsync();
            }

            return View(clinic);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateClinicHours(TimeOnly startingHour, TimeOnly finishingHour)
        {
            var clinic = await _context.Clinics.FirstOrDefaultAsync();
            if (clinic == null) return NotFound();

            if (finishingHour <= startingHour)
            {
                TempData["Error"] = "Kapanış saati açılış saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(Clinic));
            }

            var today = DateOnly.FromDateTime(DateTime.Today);

            var conflict = await _context.Appointments.AnyAsync(a =>
                a.Date >= today &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Active) &&
                (a.StartingHour < startingHour || a.FinishingHour > finishingHour));

            if (conflict)
            {
                TempData["Error"] = "Saatler değiştirilemez: bekleyen veya onaylı randevular bu saatlerin dışında kalıyor.";
                return RedirectToAction(nameof(Clinic));
            }

            clinic.StartingHour = startingHour;
            clinic.FinishingHour = finishingHour;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Clinic));
        }
        //-------------------------------------------------------------------------------------------------------------------------
        public async Task<IActionResult> Customers()
        {
            var customers = await _context.Customers.OrderBy(c => c.Name).ToListAsync();
            return View(customers);
        }
        //-------------------------------------------------------------------------------------------------------------------------
    }
}
