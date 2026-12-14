namespace Petifor.Models.Enums
{
    public static class AppointmentStatusExtensions
    {
        public static string ToTurkish(this AppointmentStatus status) => status switch
        {
            AppointmentStatus.Pending => "Beklemede",
            AppointmentStatus.Active => "Onaylandı",
            AppointmentStatus.Completed => "Tamamlandı",
            AppointmentStatus.Rejected => "Reddedildi",
            AppointmentStatus.Cancelled => "İptal Edildi",
            _ => status.ToString()
        };

        //public static string BadgeClass(this AppointmentStatus status) => status switch
        //{
        //    AppointmentStatus.Pending => "text-bg-warning",
        //    AppointmentStatus.Active => "text-bg-success",
        //    AppointmentStatus.Completed => "text-bg-primary",
        //    AppointmentStatus.Rejected => "text-bg-danger",
        //    _ => "text-bg-secondary"
        //};
    }
}