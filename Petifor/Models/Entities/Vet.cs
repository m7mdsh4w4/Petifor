namespace Petifor.Models.Entities
{
    public class Vet : ApplicationUser
    {
        public required string Name { get; set; }
        public required string Specialities { get; set; }
        public List<Service> Services { get; set; } = [];
        public TimeOnly StartingHour {  get; set; }
        public TimeOnly FinishingHour { get; set; }
    }
}
