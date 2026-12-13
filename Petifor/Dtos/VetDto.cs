namespace Petifor.Dtos
{
    public class ServiceDto
    {
        public int ServiceId { get; set; }
        public string Name { get; set; } = string.Empty;
        public double Duration { get; set; }   
        public int Price { get; set; }
    }

    public class VetDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Specialities { get; set; } = string.Empty;
        public TimeOnly StartingHour { get; set; }
        public TimeOnly FinishingHour { get; set; }
        public List<ServiceDto> Services { get; set; } = [];
    }

    public class AvailableVetDto
    {
        public string VetId { get; set; } = string.Empty;
        public string VetName { get; set; } = string.Empty;
        public string Specialities { get; set; } = string.Empty;
        public List<string> Slots { get; set; } = []; 
    }
}