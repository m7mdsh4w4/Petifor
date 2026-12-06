using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;
using Petifor.ViewModels;

namespace Petifor.Controllers
{
    [Authorize(Roles = "Admin,Customer")]
    public class PetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PetsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private bool IsAdmin => User.IsInRole("Admin");
        private string CurrentUserId => _userManager.GetUserId(User)!;

        // ---------- INDEX ----------
        [HttpGet]
        public async Task<IActionResult> Index(string? customerId)
        {
            // admin: the customer comes from the URL. customer: always themselves.
            if (IsAdmin && string.IsNullOrEmpty(customerId))
                return RedirectToAction("Customers", "Admin");

            var ownerId = IsAdmin ? customerId! : CurrentUserId;

            var owner = await _context.Customers.FirstOrDefaultAsync(c => c.Id == ownerId);
            if (owner == null) return NotFound();

            var pets = await _context.Pets
                .Where(p => p.CustomerId == ownerId)
                .OrderBy(p => p.Name)
                .ToListAsync();

            ViewBag.Owner = owner;
            return View(pets);
        }

        // ---------- CREATE ----------
        [HttpGet]
        public async Task<IActionResult> Create(string? customerId)
        {
            if (IsAdmin && string.IsNullOrEmpty(customerId))
                return RedirectToAction("Customers", "Admin");

            var ownerId = IsAdmin ? customerId! : CurrentUserId;

            if (!await _context.Customers.AnyAsync(c => c.Id == ownerId)) return NotFound();

            return View(new PetViewModel
            {
                CustomerId = ownerId,
                BirthDate = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetViewModel model)
        {
            // customers can't choose the owner: it's always them
            var ownerId = IsAdmin ? model.CustomerId : CurrentUserId;
            if (string.IsNullOrEmpty(ownerId)) return NotFound();

            var owner = await _context.Customers.FirstOrDefaultAsync(c => c.Id == ownerId);
            if (owner == null) return NotFound();

            ValidateExtra(model);
            if (!ModelState.IsValid)
            {
                model.CustomerId = owner.Id;
                return View(model);
            }

            var pet = new Pet
            {
                Name = model.Name,
                Type = model.Type,
                Breed = model.Breed,
                BirthDate = model.BirthDate,
                Weight = model.Weight,
                CustomerId = owner.Id,
                Customer = owner
            };

            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();

            return RedirectToList(owner.Id);
        }

        // ---------- EDIT ----------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var pet = await FindPetAsync(id);
            if (pet == null) return NotFound();

            return View(new PetViewModel
            {
                PetId = pet.PetId,
                Name = pet.Name,
                Type = pet.Type,
                Breed = pet.Breed,
                BirthDate = pet.BirthDate,
                Weight = pet.Weight,
                CustomerId = pet.CustomerId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PetViewModel model)
        {
            var pet = await FindPetAsync(model.PetId);
            if (pet == null) return NotFound();

            ValidateExtra(model);
            if (!ModelState.IsValid)
            {
                model.CustomerId = pet.CustomerId;
                return View(model);
            }

            // the owner never changes
            pet.Name = model.Name;
            pet.Type = model.Type;
            pet.Breed = model.Breed;
            pet.BirthDate = model.BirthDate;
            pet.Weight = model.Weight;
            await _context.SaveChangesAsync();

            return RedirectToList(pet.CustomerId);
        }

        // ---------- DETAILS ----------
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var pet = await FindPetAsync(id, includeVaccines: true);
            if (pet == null) return NotFound();

            return View(pet);
        }

        // ---------- DELETE ----------
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var pet = await FindPetAsync(id, includeVaccines: true);
            if (pet == null) return NotFound();

            return View(pet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pet = await FindPetAsync(id, includeVaccines: true);
            if (pet == null) return NotFound();

            // Rule: never delete a pet that has any appointment
            if (await _context.Appointments.AnyAsync(a => a.Pet.PetId == id))
            {
                ModelState.AddModelError(string.Empty, "Can't delete this pet because it has appointments.");
                return View("Delete", pet);
            }

            var ownerId = pet.CustomerId;
            _context.Pets.Remove(pet); // its vaccine records cascade
            await _context.SaveChangesAsync();

            return RedirectToList(ownerId);
        }

        // ---------- helpers ----------

        // Returns the pet only if the current user may see it (admin: any, customer: own).
        // Otherwise null -> the action answers NotFound.
        private async Task<Pet?> FindPetAsync(int id, bool includeVaccines = false)
        {
            var query = _context.Pets.Include(p => p.Customer).AsQueryable();
            if (includeVaccines) query = query.Include(p => p.Vaccines);

            var pet = await query.FirstOrDefaultAsync(p => p.PetId == id);
            if (pet == null) return null;

            if (!IsAdmin && pet.CustomerId != CurrentUserId) return null;

            return pet;
        }

        private void ValidateExtra(PetViewModel model)
        {
            if (model.BirthDate > DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError(nameof(PetViewModel.BirthDate), "Birth date can't be in the future.");
        }

        private IActionResult RedirectToList(string ownerId)
        {
            return IsAdmin
                ? RedirectToAction(nameof(Index), new { customerId = ownerId })
                : RedirectToAction(nameof(Index));
        }
    }
}