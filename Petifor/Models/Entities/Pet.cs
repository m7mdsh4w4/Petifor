namespace Petifor.Models.Entities
{
    public class Pet
    {
        public int PetId { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public required string Breed { get; set; }
        public DateOnly BirthDate {  get; set; }
        public required double Weight { get; set; }
        public List<VaccineRecord> Vaccines { get; set; } = [];
        public required string CustomerId { get; set; }
        public required Customer Customer {  get; set; } 
    }
}
