namespace Petifor.Dtos
{
    public class VaccineItemDto
    {
        public string VaccineName { get; set; } = string.Empty;
        public string DateGiven { get; set; } = string.Empty;
        public string? NextDoseDate { get; set; }
    }

    public class VaccineScheduleDto
    {
        public string PetName { get; set; } = string.Empty;
        public List<VaccineItemDto> Past { get; set; } = [];
        public List<VaccineItemDto> Upcoming { get; set; } = [];
    }

    public class BookedAppointmentDto
    {
        public int AppointmentId { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public string VetName { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public int Price { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}