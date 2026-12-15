using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using Petifor.Data;
using Petifor.Dtos;
using Petifor.Models.Entities;
using Petifor.Models.Enums;
using Petifor.Services;

namespace Petifor.Mcp
{
    [McpServerToolType]
    [Authorize]
    public class PetiforTools
    {
        // ---------- 1) uygun_saatler ----------
        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirli bir hizmet ve tarih için boş olan veteriner hekimleri ve başlangıç saatlerini listeler. tarih biçimi: yyyy-MM-dd")]
        public async Task<object> UygunSaatler(
            AppointmentService appointments,
            [Description("Hizmet numarası")] int hizmetId,
            [Description("Tarih, örn. 2026-12-20")] string tarih)
        {
            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out var date))
                return "Tarih biçimi geçersiz. yyyy-MM-dd kullanın.";

            if (date < DateOnly.FromDateTime(DateTime.Today))
                return "Geçmiş bir tarih seçilemez.";

            return await appointments.GetAvailableSlotsAsync(hizmetId, date);
        }

        // ---------- 2) asi_takvimi ----------
        [McpServerTool(Name = "asi_takvimi")]
        [Description("Kullanıcının kendi evcil hayvanının geçmiş ve yaklaşan aşılarını döner.")]
        public async Task<object> AsiTakvimi(
            ApplicationDbContext context,
            ClaimsPrincipal? user,
            [Description("Evcil hayvanın adı, örn. Pamuk")] string hayvanAdi)
        {
            var uid = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (uid == null) return "Kullanıcı doğrulanamadı.";

            var name = hayvanAdi.Trim().ToLower();

            // only pets that belong to the logged-in user
            var pets = await context.Pets.AsNoTracking()
                .Include(p => p.Vaccines)
                .Where(p => p.CustomerId == uid && p.Name.ToLower() == name)
                .ToListAsync();

            if (pets.Count == 0)
                return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

            var today = DateOnly.FromDateTime(DateTime.Today);

            return pets.Select(p => new VaccineScheduleDto
            {
                PetName = p.Name,
                Past = p.Vaccines
                    .Where(v => v.DateGiven <= today)
                    .OrderByDescending(v => v.DateGiven)
                    .Select(ToItem).ToList(),
                Upcoming = p.Vaccines
                    .Where(v => v.NextDoseDate != null && v.NextDoseDate >= today)
                    .OrderBy(v => v.NextDoseDate)
                    .Select(ToItem).ToList()
            }).ToList();
        }

        private static VaccineItemDto ToItem(VaccineRecord v) => new()
        {
            VaccineName = v.Name,
            DateGiven = v.DateGiven.ToString("yyyy-MM-dd"),
            NextDoseDate = v.NextDoseDate?.ToString("yyyy-MM-dd")
        };

        // ---------- 3) randevu_olustur (writes data) ----------
        [McpServerTool(Name = "randevu_olustur")]
        [Description("Kullanıcının evcil hayvanı için 'Beklemede' durumunda randevu oluşturur. Saat uygun değilse veya çakışma varsa nedenini açıklar. Veteriner numarasını ve boş saatleri önce uygun_saatler aracıyla öğrenin.")]
        public async Task<object> RandevuOlustur(
            ApplicationDbContext context,
            AppointmentService appointments,
            ClaimsPrincipal? user,
            [Description("Evcil hayvanın adı")] string hayvanAdi,
            [Description("Hizmet numarası")] int hizmetId,
            [Description("Veteriner numarası (uygun_saatler sonucundaki vetId)")] string veterinerId,
            [Description("Tarih, yyyy-MM-dd")] string tarih,
            [Description("Başlangıç saati, HH:mm")] string saat,
            [Description("Randevu sebebi")] string sebep)
        {
            var uid = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (uid == null || user == null) return "Kullanıcı doğrulanamadı.";
            if (!user.IsInRole("Customer")) return "Yalnızca hayvan sahipleri randevu oluşturabilir.";

            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out var date))
                return "Tarih biçimi geçersiz. yyyy-MM-dd kullanın.";
            if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out var start))
                return "Saat biçimi geçersiz. HH:mm kullanın.";
            if (string.IsNullOrWhiteSpace(sebep) || sebep.Length > 500)
                return "Sebep boş olamaz ve en fazla 500 karakter olmalıdır.";

            var customer = await context.Customers.FirstOrDefaultAsync(c => c.Id == uid);
            if (customer == null) return "Müşteri kaydınız bulunamadı.";

            var name = hayvanAdi.Trim().ToLower();
            var pets = await context.Pets
                .Where(p => p.CustomerId == uid && p.Name.ToLower() == name)
                .ToListAsync();
            if (pets.Count == 0) return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";
            if (pets.Count > 1) return $"'{hayvanAdi}' adında birden fazla hayvanınız var. Lütfen web sitesinden randevu alın.";
            var pet = pets[0];

            var service = await context.Services.FindAsync(hizmetId);
            if (service == null) return "Hizmet bulunamadı.";

            var vet = await context.Vets.FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (vet == null) return "Veteriner bulunamadı.";

            // the same rules as the website and the API
            var check = await appointments.ValidateSlotAsync(vet.Id, service.ServiceId, date, start);
            if (check.Error != null)
                return $"Randevu oluşturulamadı: {check.Error}";

            var appointment = new Appointment
            {
                Reason = sebep,
                Status = AppointmentStatus.Pending,
                Date = date,
                StartingHour = start,
                FinishingHour = check.End,
                Customer = customer,
                Pet = pet,
                Vet = vet,
                Service = service,
                Price = service.Price
            };

            context.Appointments.Add(appointment);
            await context.SaveChangesAsync();

            return new BookedAppointmentDto
            {
                AppointmentId = appointment.AppointmentId,
                PetName = pet.Name,
                ServiceName = service.Name,
                VetName = vet.Name,
                Date = date.ToString("yyyy-MM-dd"),
                StartTime = start.ToString("HH:mm"),
                EndTime = check.End.ToString("HH:mm"),
                Price = service.Price,
                Status = "Beklemede"
            };
        }
    }
}