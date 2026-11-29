using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using static ZentrixBarber.Common.EntityValidationConstants.Review;
using static ZentrixBarber.Common.ValidationMessages;

namespace ZentrixBarber.Web.ViewModels.Reviews
{
    public class ReviewFormViewModel
    {
        [Required(ErrorMessage = RatingMessage)]
        [Range(RatingMin, RatingMax, ErrorMessage = RatingMessage)]
        [Display(Name = "Rating")]
        public int Rating { get; set; }

        [StringLength(CommentMaxLength, ErrorMessage = MaxLengthMessage)]
        [Display(Name = "Comment (optional)")]
        public string? Comment { get; set; }

        [ValidateNever]
        public string BarberName { get; set; } = null!;

        [ValidateNever]
        public string TreatmentName { get; set; } = null!;

        [ValidateNever]
        public DateTime StartTime { get; set; }
    }
}