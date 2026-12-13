using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Models.Enums;
using Petifor.Dtos;

namespace Petifor.Services
{
    public record SlotCheck(string? Error, TimeOnly End);

    public class AppointmentService
    {
        private readonly ApplicationDbContext _context;

        public AppointmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Checks whether a vet can take a service at this date/time.
        // ignoreAppointmentId is for the Edit page later (an appointment doesn't conflict with itself).
        public async Task<SlotCheck> ValidateSlotAsync(
            string vetId, int serviceId, DateOnly date, TimeOnly start, int? ignoreAppointmentId = null)
        {
            var service = await _context.Services.FindAsync(serviceId);
            if (service == null) return new SlotCheck("Service not found.", start);

            var vet = await _context.Vets
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == vetId);
            if (vet == null) return new SlotCheck("Vet not found.", start);

            if (!vet.Services.Any(s => s.ServiceId == serviceId))
                return new SlotCheck("This vet doesn't offer the selected service.", start);

            // the end time comes from the service duration (hours)
            var end = start.AddMinutes(service.Duration * 60);
            if (end <= start)
                return new SlotCheck("The appointment can't run past midnight.", end);

            var today = DateOnly.FromDateTime(DateTime.Today);
            if (date < today)
                return new SlotCheck("The date can't be in the past.", end);
            if (date == today && start <= TimeOnly.FromDateTime(DateTime.Now))
                return new SlotCheck("That time has already passed today.", end);

            var clinic = await _context.Clinics.FirstOrDefaultAsync();
            if (clinic != null && (start < clinic.StartingHour || end > clinic.FinishingHour))
                return new SlotCheck(
                    $"The clinic is open {clinic.StartingHour:HH:mm} - {clinic.FinishingHour:HH:mm}; this appointment would be {start:HH:mm} - {end:HH:mm}.", end);

            if (start < vet.StartingHour || end > vet.FinishingHour)
                return new SlotCheck(
                    $"This vet works {vet.StartingHour:HH:mm} - {vet.FinishingHour:HH:mm}; this appointment would be {start:HH:mm} - {end:HH:mm}.", end);

            // overlap: two time ranges overlap when each starts before the other ends
            var conflict = await _context.Appointments.AnyAsync(a =>
                a.Vet.Id == vetId &&
                a.Date == date &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Active) &&
                a.AppointmentId != ignoreAppointmentId &&
                a.StartingHour < end &&
                a.FinishingHour > start);

            if (conflict)
                return new SlotCheck("The vet already has an appointment that overlaps this time.", end);

            return new SlotCheck(null, end);
        }

        // Free start times (30-minute grid) per vet for a service on a date.
        // Uses ValidateSlotAsync so the booking rules live in exactly one place.
        public async Task<List<AvailableVetDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? ignoreAppointmentId = null)
        {   

            var vets = await _context.Vets.AsNoTracking()
                .Where(v => v.Services.Any(s => s.ServiceId == serviceId))
                .OrderBy(v => v.Name)
                .ToListAsync();

            var result = new List<AvailableVetDto>();

            foreach (var vet in vets)
            {
                var slots = new List<string>();

                for (var t = vet.StartingHour; t < vet.FinishingHour;)
                {
                    var check = await ValidateSlotAsync(vet.Id, serviceId, date, t, ignoreAppointmentId);
                    if (check.Error == null)
                        slots.Add(t.ToString("HH:mm"));

                    var next = t.AddMinutes(30);
                    if (next <= t) break;          // wrapped past midnight
                    t = next;
                }

                result.Add(new AvailableVetDto
                {
                    VetId = vet.Id,
                    VetName = vet.Name,
                    Specialities = vet.Specialities,
                    Slots = slots
                });
            }

            return result;
        }
    }
}