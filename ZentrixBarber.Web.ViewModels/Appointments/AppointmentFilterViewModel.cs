using ZentrixBarber.Data.Models.Enums;

namespace ZentrixBarber.Web.ViewModels.Appointments
{
    public class AppointmentFilterViewModel
    {
        public string? SearchTerm { get; set; }

        public AppointmentStatus? Status { get; set; }

        public DateTime? Date { get; set; }
    }
}