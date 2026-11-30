namespace Petifor.Models.Entities
{
    public class Clinic
    {
        public int ClinicId { get; set; }
        public required string Name { get; set; }
        public TimeOnly StartingHour { get; set; }
        public TimeOnly FinishingHour { get; set; }
        public List<Service> Services { get; set; } = [];

    }
}
