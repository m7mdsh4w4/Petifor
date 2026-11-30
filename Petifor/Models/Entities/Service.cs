namespace Petifor.Models.Entities
{
    public class Service
    {
        public int ServiceId { get; set; }
        public required string Name { get; set; }
        public required int Price { get; set; }
        public required double Duration { get; set; }
        public List<Vet> Vets { get; set; } = [];
    }
}
