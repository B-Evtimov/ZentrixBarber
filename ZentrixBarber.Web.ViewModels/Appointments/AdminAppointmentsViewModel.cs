using ZentrixBarber.Web.ViewModels.Common;

namespace ZentrixBarber.Web.ViewModels.Appointments
{
    public class AdminAppointmentsViewModel
    {
        public AppointmentFilterViewModel Filter { get; set; } = new AppointmentFilterViewModel();

        public PaginatedList<AppointmentIndexViewModel> Appointments { get; set; } = null!;
    }
}