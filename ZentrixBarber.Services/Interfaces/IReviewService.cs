using ZentrixBarber.Web.ViewModels.Reviews;

namespace ZentrixBarber.Services.Interfaces
{
    public interface IReviewService
    {
        Task<ReviewFormViewModel?> GetReviewFormAsync(int appointmentId, string clientId);

        Task<bool> CreateReviewAsync(int appointmentId, string clientId, ReviewFormViewModel model);
    }
}