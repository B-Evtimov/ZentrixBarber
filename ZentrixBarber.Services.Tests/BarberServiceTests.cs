using Microsoft.EntityFrameworkCore;
using ZentrixBarber.Data;
using ZentrixBarber.Data.Models;
using ZentrixBarber.Data.Models.Enums;
using ZentrixBarber.Services.Tests.Common;
using ZentrixBarber.Web.ViewModels.Barbers;
using ZentrixBarber.Web.ViewModels.Common;

namespace ZentrixBarber.Services.Tests
{
    [TestFixture]
    public class BarberServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private BarberService barberService = null!;

        [SetUp]
        public void SetUp()
        {
            dbContext = TestDbContextFactory.Create();
            barberService = new BarberService(dbContext);
        }

        [TearDown]
        public void TearDown()
        {
            dbContext.Dispose();
        }

        [Test]
        public async Task GetActiveBarbersAsync_ReturnsOnlyActiveBarbers()
        {
            Barber barber = await dbContext.Barbers.FirstAsync(b => b.Id == 3);
            barber.IsActive = false;
            await dbContext.SaveChangesAsync();

            PaginatedList<BarberIndexViewModel> result = await barberService.GetActiveBarbersAsync(1);

            Assert.That(result.Count(), Is.EqualTo(2));
            Assert.That(result.Any(b => b.Id == 3), Is.False);
        }

        [Test]
        public async Task GetActiveBarbersAsync_CalculatesAverageRating()
        {
            Appointment first = TestDbContextFactory.AddAppointment(dbContext, DateTime.Today.AddDays(-2).AddHours(10), status: AppointmentStatus.Completed);
            Appointment second = TestDbContextFactory.AddAppointment(dbContext, DateTime.Today.AddDays(-1).AddHours(10), status: AppointmentStatus.Completed);
            dbContext.Reviews.AddRange(
                new Review { AppointmentId = first.Id, Rating = 5 },
                new Review { AppointmentId = second.Id, Rating = 4 });
            await dbContext.SaveChangesAsync();

            PaginatedList<BarberIndexViewModel> result = await barberService.GetActiveBarbersAsync(1);
            BarberIndexViewModel martin = result.Single(b => b.Id == 1);
            BarberIndexViewModel george = result.Single(b => b.Id == 2);

            Assert.That(martin.AverageRating, Is.EqualTo(4.5));
            Assert.That(martin.ReviewsCount, Is.EqualTo(2));
            Assert.That(george.AverageRating, Is.Null);
        }

        [Test]
        public async Task GetBarberDetailsAsync_ReturnsTreatmentsAndLatestReviews()
        {
            Appointment appointment = TestDbContextFactory.AddAppointment(dbContext, DateTime.Today.AddDays(-1).AddHours(10), status: AppointmentStatus.Completed);
            dbContext.Reviews.Add(new Review { AppointmentId = appointment.Id, Rating = 5, Comment = "Great" });
            await dbContext.SaveChangesAsync();

            BarberDetailsViewModel? result = await barberService.GetBarberDetailsAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.FullName, Is.EqualTo("Martin Atanasov"));
            Assert.That(result.Treatments.Count(), Is.EqualTo(5));
            Assert.That(result.LatestReviews.Single().Comment, Is.EqualTo("Great"));
        }

        [Test]
        public async Task GetBarberDetailsAsync_ReturnsNullForInactiveOrMissingBarber()
        {
            Barber barber = await dbContext.Barbers.FirstAsync(b => b.Id == 2);
            barber.IsActive = false;
            await dbContext.SaveChangesAsync();

            Assert.That(await barberService.GetBarberDetailsAsync(2), Is.Null);
            Assert.That(await barberService.GetBarberDetailsAsync(999), Is.Null);
        }

        [Test]
        public async Task GetAllBarbersAsync_IncludesInactiveBarbersAndCountsUpcomingAppointments()
        {
            Barber barber = await dbContext.Barbers.FirstAsync(b => b.Id == 3);
            barber.IsActive = false;
            await dbContext.SaveChangesAsync();
            TestDbContextFactory.AddAppointment(dbContext, TestDbContextFactory.FutureDate(1, 10));
            TestDbContextFactory.AddAppointment(dbContext, DateTime.Today.AddDays(-3).AddHours(10));

            List<AdminBarberIndexViewModel> result = (await barberService.GetAllBarbersAsync()).ToList();

            Assert.That(result.Count, Is.EqualTo(3));
            Assert.That(result.Last().IsActive, Is.False);
            Assert.That(result.Single(b => b.Id == 1).UpcomingAppointmentsCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GetBarberForEditAsync_ReturnsSelectedTreatmentsAndAllOptions()
        {
            BarberFormViewModel? model = await barberService.GetBarberForEditAsync(3);

            Assert.That(model, Is.Not.Null);
            Assert.That(model!.SelectedTreatmentIds, Is.EquivalentTo(new[] { 1, 3, 4 }));
            Assert.That(model.Treatments.Count(), Is.EqualTo(6));
        }

        [Test]
        public async Task GetBarberForEditAsync_ReturnsNullForMissingBarber()
        {
            Assert.That(await barberService.GetBarberForEditAsync(999), Is.Null);
        }

        [Test]
        public async Task CreateBarberAsync_SavesBarberAndIgnoresUnknownTreatments()
        {
            BarberFormViewModel model = new BarberFormViewModel
            {
                FullName = "  New Barber  ",
                YearsOfExperience = 2,
                SelectedTreatmentIds = new List<int> { 1, 2, 999, 2 }
            };

            int id = await barberService.CreateBarberAsync(model);

            Barber saved = await dbContext.Barbers.Include(b => b.BarberTreatments).FirstAsync(b => b.Id == id);
            Assert.That(saved.FullName, Is.EqualTo("New Barber"));
            Assert.That(saved.IsActive, Is.True);
            Assert.That(saved.BarberTreatments.Select(bt => bt.TreatmentId), Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public async Task UpdateBarberAsync_UpdatesDataAndSynchronizesTreatments()
        {
            BarberFormViewModel model = new BarberFormViewModel
            {
                FullName = "Lazar S.",
                Bio = "Updated bio",
                YearsOfExperience = 10,
                SelectedTreatmentIds = new List<int> { 3, 6 }
            };

            bool updated = await barberService.UpdateBarberAsync(3, model);

            Barber saved = await dbContext.Barbers.Include(b => b.BarberTreatments).FirstAsync(b => b.Id == 3);
            Assert.That(updated, Is.True);
            Assert.That(saved.FullName, Is.EqualTo("Lazar S."));
            Assert.That(saved.YearsOfExperience, Is.EqualTo(10));
            Assert.That(saved.BarberTreatments.Select(bt => bt.TreatmentId), Is.EquivalentTo(new[] { 3, 6 }));
        }

        [Test]
        public async Task UpdateBarberAsync_ReturnsFalseForMissingBarber()
        {
            BarberFormViewModel model = new BarberFormViewModel { FullName = "Nobody", YearsOfExperience = 1 };

            Assert.That(await barberService.UpdateBarberAsync(999, model), Is.False);
        }

        [Test]
        public async Task ToggleActiveAsync_SwitchesStateAndReturnsNullForMissingBarber()
        {
            bool? firstToggle = await barberService.ToggleActiveAsync(1);
            bool? secondToggle = await barberService.ToggleActiveAsync(1);

            Assert.That(firstToggle, Is.False);
            Assert.That(secondToggle, Is.True);
            Assert.That(await barberService.ToggleActiveAsync(999), Is.Null);
        }
    }
}
