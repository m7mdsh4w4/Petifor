using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;
using Petifor.Models.Enums;
using Petifor.ViewModels;

namespace Petifor.Controllers
{
    [Authorize(Roles = "Admin,Vet")]
    public class VaccineRecordsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VaccineRecordsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private bool IsAdmin => User.IsInRole("Admin");
        private string CurrentUserId => _userManager.GetUserId(User)!;

        // admin: any pet. vet: only pets they have a live appointment with.
        private async Task<bool> CanAccessPetAsync(int petId)
        {
            if (IsAdmin) return true;
            var uid = CurrentUserId;
            return await _context.Appointments.AnyAsync(a =>
                a.Vet.Id == uid &&
                a.Pet.PetId == petId &&
                a.Status != AppointmentStatus.Rejected &&
                a.Status != AppointmentStatus.Cancelled);
        }

        [HttpGet]
        public async Task<IActionResult> Index(int petId)
        {
            if (!await CanAccessPetAsync(petId)) return NotFound();

            var pet = await _context.Pets
                .Include(p => p.Customer)
                .Include(p => p.Vaccines)
                .FirstOrDefaultAsync(p => p.PetId == petId);
            if (pet == null) return NotFound();

            return View(pet);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int petId)
        {
            if (!await CanAccessPetAsync(petId)) return NotFound();
            if (!await _context.Pets.AnyAsync(p => p.PetId == petId)) return NotFound();

            return View(new VaccineRecordViewModel
            {
                PetId = petId,
                DateGiven = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VaccineRecordViewModel model)
        {
            if (!await CanAccessPetAsync(model.PetId)) return NotFound();

            var pet = await _context.Pets.FindAsync(model.PetId);
            if (pet == null) return NotFound();

            ValidateDates(model, pet);
            if (!ModelState.IsValid) return View(model);

            _context.VaccineRecords.Add(new VaccineRecord
            {
                Name = model.Name,
                DateGiven = model.DateGiven,
                NextDoseDate = model.NextDoseDate,
                PetId = pet.PetId,
                Pet = pet
            });
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { petId = pet.PetId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var record = await _context.VaccineRecords.FindAsync(id);
            if (record == null || !await CanAccessPetAsync(record.PetId)) return NotFound();

            return View(new VaccineRecordViewModel
            {
                VaccineRecordId = record.VaccineRecordId,
                PetId = record.PetId,
                Name = record.Name,
                DateGiven = record.DateGiven,
                NextDoseDate = record.NextDoseDate
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(VaccineRecordViewModel model)
        {
            var record = await _context.VaccineRecords.FindAsync(model.VaccineRecordId);
            if (record == null || !await CanAccessPetAsync(record.PetId)) return NotFound();

            var pet = await _context.Pets.FindAsync(record.PetId);
            if (pet == null) return NotFound();

            model.PetId = record.PetId;
            ValidateDates(model, pet);
            if (!ModelState.IsValid) return View(model);

            record.Name = model.Name;
            record.DateGiven = model.DateGiven;
            record.NextDoseDate = model.NextDoseDate;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { petId = record.PetId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var record = await _context.VaccineRecords.FindAsync(id);
            if (record == null || !await CanAccessPetAsync(record.PetId)) return NotFound();

            var petId = record.PetId;
            _context.VaccineRecords.Remove(record);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { petId });
        }

        private void ValidateDates(VaccineRecordViewModel model, Pet pet)
        {
            if (model.DateGiven > DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError(nameof(model.DateGiven), "Date given can't be in the future.");

            if (model.DateGiven < pet.BirthDate)
                ModelState.AddModelError(nameof(model.DateGiven), "Date given can't be before the pet's birth date.");

            if (model.NextDoseDate != null && model.NextDoseDate <= model.DateGiven)
                ModelState.AddModelError(nameof(model.NextDoseDate), "Next dose must be after the date given.");
        }
    }
}