using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZentrixBarber.Services.Interfaces;
using ZentrixBarber.Web.Extensions;
using ZentrixBarber.Web.ViewModels.Reviews;
using static ZentrixBarber.Common.NotificationMessages;

namespace ZentrixBarber.Web.Controllers
{
    [Authorize]
    public class ReviewsController : Controller
    {
        private readonly IReviewService reviewService;

        public ReviewsController(IReviewService reviewService)
        {
            this.reviewService = reviewService;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int appointmentId)
        {
            ReviewFormViewModel? model = await reviewService.GetReviewFormAsync(appointmentId, User.GetUserId()!);

            if (model == null)
            {
                TempData["ErrorMessage"] = ReviewNotAllowed;
                return RedirectToAction("Mine", "Appointments");
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int appointmentId, ReviewFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ReviewFormViewModel? details = await reviewService.GetReviewFormAsync(appointmentId, User.GetUserId()!);

                if (details == null)
                {
                    TempData["ErrorMessage"] = ReviewNotAllowed;
                    return RedirectToAction("Mine", "Appointments");
                }

                model.BarberName = details.BarberName;
                model.TreatmentName = details.TreatmentName;
                model.StartTime = details.StartTime;

                return View(model);
            }

            bool created = await reviewService.CreateReviewAsync(appointmentId, User.GetUserId()!, model);

            TempData[created ? "SuccessMessage" : "ErrorMessage"] = created ? ReviewCreated : ReviewNotAllowed;

            return RedirectToAction("Mine", "Appointments");
        }
    }
}