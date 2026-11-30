namespace Petifor.Models.Entities
{
    public class VaccineRecord
    {
        public int VaccineRecordId { get; set; }
        public required string Name { get; set; }
        public DateOnly DateGiven {  get; set; }
        public DateOnly? NextDoseDate {  get; set; }
        public int PetId { get; set; }
        public required Pet Pet {  get; set; }

    }
}
