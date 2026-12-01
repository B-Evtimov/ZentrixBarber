using Microsoft.AspNetCore.Mvc.Rendering;

namespace ZentrixBarber.Web.ViewModels.Treatments
{
    public class TreatmentSearchViewModel
    {
        public string? SearchTerm { get; set; }

        public int? CategoryId { get; set; }

        public IEnumerable<SelectListItem> CategoryOptions { get; set; } = new List<SelectListItem>();

        public IEnumerable<TreatmentCategoryViewModel> Categories { get; set; } = new List<TreatmentCategoryViewModel>();
    }
}