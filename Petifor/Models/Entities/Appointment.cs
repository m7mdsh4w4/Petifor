using Petifor.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace Petifor.Models.Entities
{
    public class Appointment
    {
        public int AppointmentId { get; set; }
        [Required]
        public required string Reason { get; set; }
        public AppointmentStatus Status { get; set; }
        public TimeOnly StartingHour { get; set; }
        public TimeOnly FinishingHour { get; set; }
        public DateOnly Date {  get; set; }
        public required Customer Customer { get; set; }
        public required Pet Pet { get; set; }
        public required Vet Vet { get; set; }
        public required Service Service { get; set; }
        public int Price { get; set; }
        public string? ExamNote { get; set; }


    }
}
