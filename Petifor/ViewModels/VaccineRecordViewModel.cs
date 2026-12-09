using System.ComponentModel.DataAnnotations;

namespace Petifor.ViewModels
{
    public class VaccineRecordViewModel
    {
        public int VaccineRecordId { get; set; }
        public int PetId { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public DateOnly DateGiven { get; set; }

        public DateOnly? NextDoseDate { get; set; }
    }
}