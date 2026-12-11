using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;
using Petifor.Models.Enums;

namespace Petifor.Controllers
{
    [Authorize(Roles = "Vet")]
    public class VetPanelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VetPanelController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private string CurrentUserId => _userManager.GetUserId(User)!;

        // ---------- DASHBOARD ----------
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var uid = CurrentUserId;
            var today = DateOnly.FromDateTime(DateTime.Today);

            var vet = await _context.Vets.FirstOrDefaultAsync(v => v.Id == uid);
            if (vet == null) return NotFound();

            IQueryable<Appointment> mine = _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Customer)
                .Where(a => a.Vet.Id == uid);

            // requests waiting for an answer
            ViewBag.Pending = await mine
                .Where(a => a.Status == AppointmentStatus.Pending && a.Date >= today)
                .OrderBy(a => a.Date).ThenBy(a => a.StartingHour)
                .Take(10)
                .ToListAsync();

            // today's schedule
            var todays = await mine
                .Where(a => a.Date == today &&
                            (a.Status == AppointmentStatus.Active || a.Status == AppointmentStatus.Completed))
                .OrderBy(a => a.StartingHour)
                .ToListAsync();

            ViewBag.VetName = vet.Name;
            return View(todays);
        }

        // ---------- PROFILE (read-only info + editable hours) ----------
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var vet = await _context.Vets
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == CurrentUserId);
            if (vet == null) return NotFound();

            return View(vet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateHours(TimeOnly startingHour, TimeOnly finishingHour)
        {
            var uid = CurrentUserId;
            var vet = await _context.Vets.FirstOrDefaultAsync(v => v.Id == uid);
            if (vet == null) return NotFound();

            if (vet.StartingHour == startingHour && vet.FinishingHour == finishingHour)
                return RedirectToAction(nameof(Profile));

            if (finishingHour <= startingHour)
            {
                TempData["Error"] = "Finishing hour must be after starting hour.";
                return RedirectToAction(nameof(Profile));
            }

            var clinic = await _context.Clinics.FirstOrDefaultAsync();
            if (clinic != null && (startingHour < clinic.StartingHour || finishingHour > clinic.FinishingHour))
            {
                TempData["Error"] =
                    $"Your hours must be within the clinic hours ({clinic.StartingHour:HH:mm} - {clinic.FinishingHour:HH:mm}).";
                return RedirectToAction(nameof(Profile));
            }

            // Rule: hours can't change while pending/active appointments exist
            var today = DateOnly.FromDateTime(DateTime.Today);

            var hasOpen = await _context.Appointments.AnyAsync(a =>
                a.Vet.Id == uid &&
                a.Date >= today &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Active));
            if (hasOpen)
            {
                TempData["Error"] = "You can't change your hours while you have pending or active appointments.";
                return RedirectToAction(nameof(Profile));
            }

            vet.StartingHour = startingHour;
            vet.FinishingHour = finishingHour;
            await _context.SaveChangesAsync();

            TempData["Message"] = "Working hours updated.";
            return RedirectToAction(nameof(Profile));
        }
    }
}