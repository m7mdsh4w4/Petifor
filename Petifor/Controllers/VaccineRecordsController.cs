using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;
using Petifor.ViewModels;

namespace Petifor.Controllers
{
    // customers don't write vaccines; they read them on Pets/Details
    [Authorize(Roles = "Admin,Vet")]
    public class VaccineRecordsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VaccineRecordsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // list of one pet's vaccine records
        [HttpGet]
        public async Task<IActionResult> Index(int petId)
        {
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
            if (record == null) return NotFound();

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
            if (record == null) return NotFound();

            // the pet comes from the saved record, never from the form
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
            if (record == null) return NotFound();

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