using System.ComponentModel.DataAnnotations;

namespace Petifor.ViewModels
{
    public class BookAppointmentViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Choose a pet.")]
        public int PetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Choose a service.")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Choose a vet.")]
        public string VetId { get; set; } = string.Empty;

        [Required]
        public DateOnly Date { get; set; }

        [Required]
        public TimeOnly StartTime { get; set; }

        [Required(ErrorMessage = "Please write a reason."), StringLength(500)]
        public string Reason { get; set; } = string.Empty;
        public int AppointmentId { get; set; }   // 0 when booking, set when editing
    }
}