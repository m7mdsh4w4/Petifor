using System.ComponentModel.DataAnnotations;

namespace Petifor.ViewModels
{
    public class PetViewModel
    {
        public int PetId { get; set; }

        [Required, StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Type { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Breed { get; set; } = string.Empty;

        [Required]
        public DateOnly BirthDate { get; set; }

        [Required, Range(0.1, 500, ErrorMessage = "Weight must be between 0.1 and 500 kg.")]
        public double Weight { get; set; }

        // used by the admin so the pet is created for the right customer
        public string? CustomerId { get; set; }
    }
}