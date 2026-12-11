using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;
using Petifor.Models.Enums; // change if your AppointmentStatus enum has a different namespace

namespace Petifor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        public VetsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        // ---------- CREATE ----------
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.AllServices = await _context.Services.ToListAsync();
            return View(new Vet
            {
                Name = string.Empty,
                Specialities = string.Empty,
                StartingHour = new TimeOnly(9, 0),
                FinishingHour = new TimeOnly(18, 0)
            });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Vet model, string? Password, int[]? selectedServiceIds)
        {
            selectedServiceIds ??= Array.Empty<int>();

            // attach the ticked services to the new vet
            model.Services = await _context.Services
                .Where(s => selectedServiceIds.Contains(s.ServiceId))
                .ToListAsync();

            model.UserName = model.Email;
            ModelState.Remove(nameof(model.UserName));

            await ValidateHoursAsync(model);

            if (string.IsNullOrWhiteSpace(Password))
                ModelState.AddModelError(string.Empty, "Password is required.");

            if (!ModelState.IsValid)
            {
                ViewBag.AllServices = await _context.Services.ToListAsync();
                return View(model);
            }

            var result = await _userManager.CreateAsync(model, Password!);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                ViewBag.AllServices = await _context.Services.ToListAsync();
                return View(model);
            }

            await _userManager.AddToRoleAsync(model, "Vet");
            return RedirectToAction("Vets", "Admin");
        }
        // ---------- EDIT ----------
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {   
            if (string.IsNullOrEmpty(id)) return NotFound();

            var vet = await _context.Vets
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            ViewBag.AllServices = await _context.Services.ToListAsync();
            return View(vet);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Vet model, string? NewPassword, int[]? selectedServiceIds)
        {
            selectedServiceIds ??= Array.Empty<int>();

            var vet = await _context.Vets
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == model.Id);
            if (vet == null) return NotFound();

            ModelState.Remove(nameof(model.UserName));

            await ValidateHoursAsync(model);

            if (!ModelState.IsValid)
            {
                model.Services = await _context.Services
                    .Where(s => selectedServiceIds.Contains(s.ServiceId))
                    .ToListAsync();
                ViewBag.AllServices = await _context.Services.ToListAsync();
                return View(model);
            }

            // Rule: with Pending/Active appointments, hours can't change and services can't be removed
            if (await HasOpenAppointments(vet.Id))
            {
                var hoursChanged = vet.StartingHour != model.StartingHour
                                || vet.FinishingHour != model.FinishingHour;
                var servicesRemoved = vet.Services.Any(s => !selectedServiceIds.Contains(s.ServiceId));

                if (hoursChanged || servicesRemoved)
                {
                    ModelState.AddModelError(string.Empty,
                        "Can't change working hours or remove services while this vet has pending or active appointments.");
                    ViewBag.AllServices = await _context.Services.ToListAsync();
                    return View(vet); // shows the saved values
                }
            }

            vet.Name = model.Name;
            vet.Email = model.Email;
            vet.UserName = model.Email;
            vet.Specialities = model.Specialities;
            vet.StartingHour = model.StartingHour;
            vet.FinishingHour = model.FinishingHour;

            // sync services: remove unticked, add newly ticked
            vet.Services.RemoveAll(s => !selectedServiceIds.Contains(s.ServiceId));
            var currentIds = vet.Services.Select(s => s.ServiceId).ToList();
            var toAdd = await _context.Services
                .Where(s => selectedServiceIds.Contains(s.ServiceId) && !currentIds.Contains(s.ServiceId))
                .ToListAsync();
            vet.Services.AddRange(toAdd);

            var updateResult = await _userManager.UpdateAsync(vet);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                ViewBag.AllServices = await _context.Services.ToListAsync();
                return View(vet);
            }

            if (!string.IsNullOrWhiteSpace(NewPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(vet);
                var passResult = await _userManager.ResetPasswordAsync(vet, token, NewPassword);
                if (!passResult.Succeeded)
                {
                    foreach (var error in passResult.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);

                    ViewBag.AllServices = await _context.Services.ToListAsync();
                    return View(vet);
                }
            }

            return RedirectToAction("Vets", "Admin");
        }
        // ---------- DETAILS ----------
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var vet = await _context.Vets
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            return View(vet);
        }
        // ---------- DELETE ----------
        [HttpGet]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var vet = await _context.Vets.FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            return View(vet);
        }
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var vet = await _context.Vets.FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            // Rule: never delete a vet who has any appointment
            if (await _context.Appointments.AnyAsync(a => a.Vet.Id == id))
            {
                ModelState.AddModelError(string.Empty, "Can't delete this vet because they have appointments.");
                return View("Delete", vet);
            }

            var result = await _userManager.DeleteAsync(vet); // join rows cascade automatically
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View("Delete", vet);
            }

            return RedirectToAction("Vets", "Admin");
        }
        private Task<bool> HasOpenAppointments(string vetId)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            return _context.Appointments.AnyAsync(a =>
                a.Vet.Id == vetId &&
                a.Date >= today &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Active));
        }
        private async Task ValidateHoursAsync(Vet model)
        {
            if (model.FinishingHour <= model.StartingHour)
            {
                ModelState.AddModelError(nameof(Vet.FinishingHour), "Finishing hour must be after starting hour.");
                return;
            }

            var clinic = await _context.Clinics.FirstOrDefaultAsync();
            if (clinic != null &&
                (model.StartingHour < clinic.StartingHour || model.FinishingHour > clinic.FinishingHour))
            {
                ModelState.AddModelError(string.Empty,
                    $"Vet hours must be within the clinic hours ({clinic.StartingHour:HH:mm} - {clinic.FinishingHour:HH:mm}).");
            }
        }
    }
}