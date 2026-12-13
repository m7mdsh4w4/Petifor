using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petifor.Data;
using Petifor.Dtos;

namespace Petifor.Controllers.Api
{
    [ApiController]
    [Route("api/vets")]
    [Authorize]
    public class VetsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly Petifor.Services.AppointmentService _appointments;

        public VetsApiController(ApplicationDbContext context,
                                 Petifor.Services.AppointmentService appointments)
        {
            _context = context;
            _appointments = appointments;
        }

        // GET /api/vets            -> all vets
        // GET /api/vets?serviceId=2 -> only vets that offer that service
        [HttpGet]
        public async Task<ActionResult<List<VetDto>>> GetAll(int? serviceId)
        {
            var query = _context.Vets.AsNoTracking().AsQueryable();

            if (serviceId != null)
                query = query.Where(v => v.Services.Any(s => s.ServiceId == serviceId.Value));

            var vets = await query
                .OrderBy(v => v.Name)
                .Select(v => new VetDto
                {
                    Id = v.Id,
                    Name = v.Name,
                    Specialities = v.Specialities,
                    StartingHour = v.StartingHour,
                    FinishingHour = v.FinishingHour,
                    Services = v.Services.Select(s => new ServiceDto
                    {
                        ServiceId = s.ServiceId,
                        Name = s.Name,
                        Duration = s.Duration,
                        Price = s.Price
                    }).ToList()
                })
                .ToListAsync();

            return Ok(vets);                       // 200
        }


        // GET /api/vets/available?serviceId=3&date=2026-12-20
        [HttpGet("available")]
        public async Task<ActionResult<List<AvailableVetDto>>> GetAvailable(int serviceId, DateOnly date, int? ignoreAppointmentId)
        {
            if (!await _context.Services.AnyAsync(s => s.ServiceId == serviceId))
                return NotFound(new { message = "Hizmet bulunamadı." });

            if (date < DateOnly.FromDateTime(DateTime.Today))
                return BadRequest(new { message = "Geçmiş bir tarih seçilemez." });

            var result = await _appointments.GetAvailableSlotsAsync(serviceId, date, ignoreAppointmentId);
            return Ok(result);
        }
        // GET /api/vets/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<VetDto>> GetById(string id)
        {
            var vet = await _context.Vets.AsNoTracking()
                .Where(v => v.Id == id)
                .Select(v => new VetDto
                {
                    Id = v.Id,
                    Name = v.Name,
                    Specialities = v.Specialities,
                    StartingHour = v.StartingHour,
                    FinishingHour = v.FinishingHour,
                    Services = v.Services.Select(s => new ServiceDto
                    {
                        ServiceId = s.ServiceId,
                        Name = s.Name,
                        Duration = s.Duration,
                        Price = s.Price
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (vet == null) return NotFound();    // 404
            return Ok(vet);                        // 200
        }
    }
}