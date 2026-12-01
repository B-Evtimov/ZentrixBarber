using Microsoft.AspNetCore.Mvc;
using ZentrixBarber.Services.Interfaces;
using ZentrixBarber.Web.ViewModels.Treatments;

namespace ZentrixBarber.Web.Controllers
{
    public class TreatmentsController : Controller
    {
        private readonly ITreatmentService treatmentService;

        public TreatmentsController(ITreatmentService treatmentService)
        {
            this.treatmentService = treatmentService;

        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, int? categoryId)
        {
            TreatmentSearchViewModel model = await treatmentService.SearchTreatmentsAsync(searchTerm, categoryId);

            return View(model);
        }


    }
}
