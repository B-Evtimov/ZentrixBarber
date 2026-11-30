using Microsoft.AspNetCore.Mvc;
using ZentrixBarber.Services.Interfaces;
using ZentrixBarber.Web.ViewModels.Barbers;
using ZentrixBarber.Web.ViewModels.Common;

namespace ZentrixBarber.Web.Controllers
{
    public class BarbersController : Controller
    {
        private readonly IBarberService barberService;

        public BarbersController(IBarberService barberService)
        {
            this.barberService = barberService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            PaginatedList<BarberIndexViewModel> barbers = await barberService.GetActiveBarbersAsync(page);

            return View(barbers);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            BarberDetailsViewModel? model = await barberService.GetBarberDetailsAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }
    }
}