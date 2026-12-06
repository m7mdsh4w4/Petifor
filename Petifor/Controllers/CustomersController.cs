using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;

namespace Petifor.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CustomersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CustomersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // the list lives at Admin/Customers
        public IActionResult Index() => RedirectToAction("Customers", "Admin");

        // ---------- CREATE ----------
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email")] Customer model, string? Password)
        {
            model.UserName = model.Email;

            if (string.IsNullOrWhiteSpace(Password))
                ModelState.AddModelError(string.Empty, "Password is required.");

            if (!ModelState.IsValid) return View(model);

            var result = await _userManager.CreateAsync(model, Password!);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            await _userManager.AddToRoleAsync(model, "Customer");
            return RedirectToAction("Customers", "Admin");
        }

        // ---------- EDIT ----------
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound();

            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([Bind("Id,Name,Email")] Customer model, string? NewPassword)
        {
            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == model.Id);
            if (customer == null) return NotFound();

            if (!ModelState.IsValid) return View(model);

            customer.Name = model.Name;
            customer.Email = model.Email;
            customer.UserName = model.Email;

            var updateResult = await _userManager.UpdateAsync(customer);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(customer);
            }

            if (!string.IsNullOrWhiteSpace(NewPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(customer);
                var passResult = await _userManager.ResetPasswordAsync(customer, token, NewPassword);
                if (!passResult.Succeeded)
                {
                    foreach (var error in passResult.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);
                    return View(customer);
                }
            }

            return RedirectToAction("Customers", "Admin");
        }

        // ---------- DETAILS ----------
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var customer = await _context.Customers
                .Include(c => c.Pets)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound();

            return View(customer);
        }

        // ---------- DELETE ----------
        [HttpGet]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var customer = await _context.Customers
                .Include(c => c.Pets)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound();

            return View(customer);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var customer = await _context.Customers
                .Include(c => c.Pets)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound();

            // Rule: never delete a customer who has any appointment
            if (await _context.Appointments.AnyAsync(a => a.Customer.Id == id))
            {
                ModelState.AddModelError(string.Empty, "Can't delete this customer because they have appointments.");
                return View("Delete", customer);
            }

            var result = await _userManager.DeleteAsync(customer); // their pets and vaccine records cascade
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View("Delete", customer);
            }

            return RedirectToAction("Customers", "Admin");
        }
    }
}