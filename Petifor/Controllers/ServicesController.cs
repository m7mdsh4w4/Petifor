using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;
using Petifor.Models.Enums;

namespace Petifor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // the list lives at Admin/Services
        public IActionResult Index() => RedirectToAction("Services", "Admin");

        // ---------- CREATE ----------
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Price,Duration")] Service model)
        {
            ValidateValues(model);
            if (!ModelState.IsValid) return View(model);

            _context.Services.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction("Services", "Admin");
        }

        // ---------- EDIT ----------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null) return NotFound();
            return View(service);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([Bind("ServiceId,Name,Price,Duration")] Service model)
        {
            var service = await _context.Services.FindAsync(model.ServiceId);
            if (service == null) return NotFound();

            ValidateValues(model);

            // Rule: duration can't change while pending/active appointments use this service
            var today = DateOnly.FromDateTime(DateTime.Today);

            // Rule: duration can't change while pending/active appointments use this service
            if (service.Duration != model.Duration &&
                await _context.Appointments.AnyAsync(a =>
                    a.Service.ServiceId == service.ServiceId &&
                    a.Date >= today &&
                    (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Active)))
            {
                ModelState.AddModelError(nameof(Service.Duration),
                    "Can't change the duration while pending or active appointments use this service.");
            }

            if (!ModelState.IsValid) return View(model);

            service.Name = model.Name;
            service.Price = model.Price;
            service.Duration = model.Duration;
            await _context.SaveChangesAsync();

            return RedirectToAction("Services", "Admin");
        }

        // ---------- DELETE ----------
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null) return NotFound();
            return View(service);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null) return NotFound();

            // Rule: never delete a service that has any appointment
            if (await _context.Appointments.AnyAsync(a => a.Service.ServiceId == id))
            {
                ModelState.AddModelError(string.Empty, "Can't delete this service because it has appointments.");
                return View("Delete", service);
            }

            _context.Services.Remove(service); // vet links (ServiceVet rows) cascade automatically
            await _context.SaveChangesAsync();
            return RedirectToAction("Services", "Admin");
        }

        private void ValidateValues(Service s)
        {
            if (s.Price < 0)
                ModelState.AddModelError(nameof(Service.Price), "Price can't be negative.");
            if (s.Duration <= 0)
                ModelState.AddModelError(nameof(Service.Duration), "Duration must be more than 0.");
        }
    }
}