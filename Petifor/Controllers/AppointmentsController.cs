using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Entities;
using Petifor.Models.Enums;
using Petifor.Services;
using Petifor.ViewModels;

namespace Petifor.Controllers
{
    [Authorize(Roles = "Admin,Vet,Customer")]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppointmentService _appointments;

        public AppointmentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            AppointmentService appointments)
        {
            _context = context;
            _userManager = userManager;
            _appointments = appointments;
        }

        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsVet => User.IsInRole("Vet");
        private string CurrentUserId => _userManager.GetUserId(User)!;

        // ---------- INDEX: each role sees its own slice ----------
        [HttpGet]
        public async Task<IActionResult> Index(AppointmentStatus? status, string? customerId)
        {
            var uid = CurrentUserId;

            var query = _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Vet)
                .Include(a => a.Customer)
                .AsQueryable();

            if (!IsAdmin)
            {
                query = IsVet
                    ? query.Where(a => a.Vet.Id == uid)         // vet: assigned to me
                    : query.Where(a => a.Customer.Id == uid);   // customer: mine
            }

            // admin only: filter by one customer (from the Customers page)
            if (IsAdmin && !string.IsNullOrEmpty(customerId))
                query = query.Where(a => a.Customer.Id == customerId);

            if (status != null)
                query = query.Where(a => a.Status == status);

            var list = await query
                .OrderByDescending(a => a.Date)
                .ThenBy(a => a.StartingHour)
                .ToListAsync();

            ViewBag.Status = status;
            return View(list);
        }

        // ---------- DETAILS ----------
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var appointment = await FindAppointmentAsync(id);
            if (appointment == null) return NotFound();

            return View(appointment);
        }

        // ---------- CREATE (customers only) ----------
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Create(int? serviceId)
        {
            await LoadListsAsync();
            return View(new BookAppointmentViewModel
            {
                Date = DateOnly.FromDateTime(DateTime.Today),
                StartTime = new TimeOnly(9, 0),
                ServiceId = serviceId ?? 0
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Create(BookAppointmentViewModel model)
        {
            var uid = CurrentUserId;

            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == uid);
            if (customer == null) return Forbid();

            // the pet must belong to the logged-in customer, whatever id was posted
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == model.PetId && p.CustomerId == uid);
            var service = await _context.Services.FindAsync(model.ServiceId);
            var vet = await _context.Vets.FirstOrDefaultAsync(v => v.Id == model.VetId);

            if (pet == null) AddErrorOnce(nameof(model.PetId), "Choose one of your pets.");
            if (service == null) AddErrorOnce(nameof(model.ServiceId), "Choose a service.");
            if (vet == null) AddErrorOnce(nameof(model.VetId), "Choose a vet.");

            var end = model.StartTime;
            if (pet != null && service != null && vet != null)
            {
                var check = await _appointments.ValidateSlotAsync(vet.Id, service.ServiceId, model.Date, model.StartTime);
                if (check.Error != null) ModelState.AddModelError(string.Empty, check.Error);
                end = check.End;
            }

            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return View(model);
            }

            var appointment = new Appointment
            {
                Reason = model.Reason,
                Status = AppointmentStatus.Pending,
                Date = model.Date,
                StartingHour = model.StartTime,
                FinishingHour = end,
                Customer = customer,
                Pet = pet!,
                Vet = vet!,
                Service = service!,
                Price = service!.Price      // copied now, so later price changes don't rewrite history
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        // ---------- STATUS ACTIONS (all POST) ----------

        // Pending -> Active
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Vet")]
        public async Task<IActionResult> Approve(int id)
        {
            var a = await FindAppointmentAsync(id);
            if (a == null) return NotFound();

            if (a.Status != AppointmentStatus.Pending)
                return Fail(id, "Only pending appointments can be approved.");
            if (StartsAt(a) <= DateTime.Now)
                return Fail(id, "This appointment's time has already passed.");

            a.Status = AppointmentStatus.Active;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // Pending -> Rejected
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Vet")]
        public async Task<IActionResult> Reject(int id)
        {
            var a = await FindAppointmentAsync(id);
            if (a == null) return NotFound();

            if (a.Status != AppointmentStatus.Pending)
                return Fail(id, "Only pending appointments can be rejected.");

            a.Status = AppointmentStatus.Rejected;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // Pending or Active -> Cancelled (customers only before it starts)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var a = await FindAppointmentAsync(id);
            if (a == null) return NotFound();

            if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Active)
                return Fail(id, "Only pending or active appointments can be cancelled.");

            if (!IsAdmin && !IsVet && StartsAt(a) <= DateTime.Now)
                return Fail(id, "You can't cancel an appointment that has already started.");

            a.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // Active -> Completed (+ exam note)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Vet")]
        public async Task<IActionResult> Complete(int id, string? examNote)
        {
            var a = await FindAppointmentAsync(id);
            if (a == null) return NotFound();

            if (a.Status != AppointmentStatus.Active)
                return Fail(id, "Only active appointments can be completed.");
            if (a.Date > DateOnly.FromDateTime(DateTime.Today))
                return Fail(id, "You can't complete an appointment before its date.");
            if (string.IsNullOrWhiteSpace(examNote))
                return Fail(id, "Write an exam note before completing.");
            if (examNote.Length > 2000)
                return Fail(id, "The exam note is too long (max 2000 characters).");

            a.ExamNote = examNote.Trim();
            a.Status = AppointmentStatus.Completed;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- EDIT (customer, own appointment) ----------
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Edit(int id)
        {
            var a = await FindAppointmentAsync(id);
            if (a == null) return NotFound();

            if (!CanCustomerEdit(a))
                return Fail(id, "Only pending or active appointments that haven't started can be edited.");

            await LoadListsAsync();
            return View("Create", new BookAppointmentViewModel
            {
                AppointmentId = a.AppointmentId,
                PetId = a.Pet.PetId,
                ServiceId = a.Service.ServiceId,
                VetId = a.Vet.Id,
                Date = a.Date,
                StartTime = a.StartingHour,
                Reason = a.Reason
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Edit(BookAppointmentViewModel model)
        {
            var a = await FindAppointmentAsync(model.AppointmentId);   // null if it isn't theirs
            if (a == null) return NotFound();

            if (!CanCustomerEdit(a))
                return Fail(a.AppointmentId, "Only pending or active appointments that haven't started can be edited.");

            var uid = CurrentUserId;
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.PetId == model.PetId && p.CustomerId == uid);
            var service = await _context.Services.FindAsync(model.ServiceId);
            var vet = await _context.Vets.FirstOrDefaultAsync(v => v.Id == model.VetId);

            if (pet == null) AddErrorOnce(nameof(model.PetId), "Choose one of your pets.");
            if (service == null) AddErrorOnce(nameof(model.ServiceId), "Choose a service.");
            if (vet == null) AddErrorOnce(nameof(model.VetId), "Choose a vet.");

            var end = model.StartTime;
            if (pet != null && service != null && vet != null)
            {
                // ignoreAppointmentId: this appointment must not conflict with itself
                var check = await _appointments.ValidateSlotAsync(
                    vet.Id, service.ServiceId, model.Date, model.StartTime, a.AppointmentId);
                if (check.Error != null) ModelState.AddModelError(string.Empty, check.Error);
                end = check.End;
            }

            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return View("Create", model);
            }

            // keep the old price unless the service changed
            if (a.Service.ServiceId != service!.ServiceId) a.Price = service.Price;

            a.Pet = pet!;
            a.Service = service;
            a.Vet = vet!;
            a.Date = model.Date;
            a.StartingHour = model.StartTime;
            a.FinishingHour = end;
            a.Reason = model.Reason;
            a.Status = AppointmentStatus.Pending;   // the vet has to approve the new version

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = a.AppointmentId });
        }
        // ---------- helpers ----------
        private static bool CanCustomerEdit(Appointment a) =>
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Active)
            && StartsAt(a) > DateTime.Now;
        private static DateTime StartsAt(Appointment a) => a.Date.ToDateTime(a.StartingHour);

        private IActionResult Fail(int id, string message)
        {
            TempData["Error"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }
        // Returns the appointment only if the current user may see it, otherwise null -> NotFound.
        private async Task<Appointment?> FindAppointmentAsync(int id)
        {
            var uid = CurrentUserId;

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Vet)
                .Include(a => a.Customer)
                .FirstOrDefaultAsync(a => a.AppointmentId == id);
            if (appointment == null) return null;

            if (IsAdmin) return appointment;
            if (IsVet) return appointment.Vet.Id == uid ? appointment : null;
            return appointment.Customer.Id == uid ? appointment : null;
        }

        private async Task LoadListsAsync()
        {
            var uid = CurrentUserId;
            ViewBag.Pets = await _context.Pets.Where(p => p.CustomerId == uid).OrderBy(p => p.Name).ToListAsync();
            ViewBag.Services = await _context.Services.OrderBy(s => s.Name).ToListAsync();
            ViewBag.Vets = await _context.Vets.Include(v => v.Services).OrderBy(v => v.Name).ToListAsync();
        }

        private void AddErrorOnce(string key, string message)
        {
            if (ModelState.TryGetValue(key, out var entry) && entry.Errors.Count > 0) return;
            ModelState.AddModelError(key, message);
        }
    }
}