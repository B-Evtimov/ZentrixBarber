namespace ZentrixBarber.Web.ViewModels.Reviews
{
    public class ReviewViewModel
    {
        public int Rating { get; set; }

        public string? Comment { get; set; }

        public string ClientName { get; set; } = null!;

        public string TreatmentName { get; set; } = null!;

        public DateTime CreatedOn { get; set; }
    }
}