using Microsoft.EntityFrameworkCore;
using ZentrixBarber.Data;
using ZentrixBarber.Data.Models;
using ZentrixBarber.Services.Tests.Common;
using ZentrixBarber.Web.ViewModels.Treatments;

namespace ZentrixBarber.Services.Tests
{
    [TestFixture]
    public class TreatmentServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private TreatmentService treatmentService = null!;

        [SetUp]
        public void SetUp()
        {
            dbContext = TestDbContextFactory.Create();
            treatmentService = new TreatmentService(dbContext);
        }

        [TearDown]
        public void TearDown()
        {
            dbContext.Dispose();
        }

        [Test]
        public async Task SearchTreatmentsAsync_WithoutFilters_ReturnsAllCategoriesAndTreatments()
        {
            TreatmentSearchViewModel result = await treatmentService.SearchTreatmentsAsync(null, null);

            Assert.That(result.Categories.Count(), Is.EqualTo(3));
            Assert.That(result.Categories.Sum(c => c.Treatments.Count()), Is.EqualTo(6));
            Assert.That(result.CategoryOptions.Count(), Is.EqualTo(3));
        }

        [Test]
        public async Task SearchTreatmentsAsync_BySearchTerm_ReturnsOnlyMatchingTreatments()
        {
            TreatmentSearchViewModel result = await treatmentService.SearchTreatmentsAsync("  Fade ", null);

            Assert.That(result.SearchTerm, Is.EqualTo("Fade"));
            Assert.That(result.Categories.Count(), Is.EqualTo(1));
            Assert.That(result.Categories.Single().Treatments.Single().Name, Is.EqualTo("Skin Fade"));
        }

        [Test]
        public async Task SearchTreatmentsAsync_ByCategory_ReturnsOnlyThatCategory()
        {
            TreatmentSearchViewModel result = await treatmentService.SearchTreatmentsAsync(null, 2);

            Assert.That(result.Categories.Single().Name, Is.EqualTo("Beard Grooming"));
            Assert.That(result.Categories.Single().Treatments.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task SearchTreatmentsAsync_WithNoMatches_ReturnsNoCategories()
        {
            TreatmentSearchViewModel result = await treatmentService.SearchTreatmentsAsync("zzz", null);

            Assert.That(result.Categories, Is.Empty);
        }

        [Test]
        public async Task SearchTreatmentsAsync_TruncatesVeryLongSearchTerm()
        {
            TreatmentSearchViewModel result = await treatmentService.SearchTreatmentsAsync(new string('a', 80), null);

            Assert.That(result.SearchTerm!.Length, Is.EqualTo(50));
        }

        [Test]
        public async Task GetAllTreatmentsAsync_ReturnsCountsOfBarbersAndAppointments()
        {
            TestDbContextFactory.AddAppointment(dbContext, TestDbContextFactory.FutureDate(1, 10), treatmentId: 1);

            List<AdminTreatmentIndexViewModel> result = (await treatmentService.GetAllTreatmentsAsync()).ToList();
            AdminTreatmentIndexViewModel classic = result.Single(t => t.Id == 1);

            Assert.That(result.Count, Is.EqualTo(6));
            Assert.That(classic.BarbersCount, Is.EqualTo(3));
            Assert.That(classic.AppointmentsCount, Is.EqualTo(1));
        }

        [Test]
        public async Task GetTreatmentSummaryAsync_ReturnsSummaryOrNull()
        {
            AdminTreatmentIndexViewModel? summary = await treatmentService.GetTreatmentSummaryAsync(6);

            Assert.That(summary!.Name, Is.EqualTo("Haircut & Beard"));
            Assert.That(summary.CategoryName, Is.EqualTo("Combo"));
            Assert.That(await treatmentService.GetTreatmentSummaryAsync(999), Is.Null);
        }

        [Test]
        public async Task GetTreatmentForEditAsync_ReturnsFormWithCategories()
        {
            TreatmentFormViewModel? model = await treatmentService.GetTreatmentForEditAsync(2);

            Assert.That(model!.Name, Is.EqualTo("Skin Fade"));
            Assert.That(model.Price, Is.EqualTo(18.00m));
            Assert.That(model.Categories.Count(), Is.EqualTo(3));
            Assert.That(await treatmentService.GetTreatmentForEditAsync(999), Is.Null);
        }

        [Test]
        public async Task CategoryExistsAsync_ReturnsCorrectResult()
        {
            Assert.That(await treatmentService.CategoryExistsAsync(1), Is.True);
            Assert.That(await treatmentService.CategoryExistsAsync(999), Is.False);
        }

        [Test]
        public async Task CreateTreatmentAsync_SavesTrimmedTreatment()
        {
            TreatmentFormViewModel model = new TreatmentFormViewModel
            {
                Name = "  Royal Shave ",
                Description = " Premium ",
                Price = 17.50m,
                DurationMinutes = 40,
                CategoryId = 2
            };

            await treatmentService.CreateTreatmentAsync(model);

            Treatment saved = await dbContext.Treatments.SingleAsync(t => t.Name == "Royal Shave");
            Assert.That(saved.Description, Is.EqualTo("Premium"));
            Assert.That(saved.Price, Is.EqualTo(17.50m));
        }

        [Test]
        public async Task UpdateTreatmentAsync_UpdatesExistingAndReturnsFalseForMissing()
        {
            TreatmentFormViewModel model = new TreatmentFormViewModel
            {
                Name = "Classic Cut",
                Price = 16.00m,
                DurationMinutes = 35,
                CategoryId = 1
            };

            bool updated = await treatmentService.UpdateTreatmentAsync(1, model);

            Treatment saved = await dbContext.Treatments.SingleAsync(t => t.Id == 1);
            Assert.That(updated, Is.True);
            Assert.That(saved.Name, Is.EqualTo("Classic Cut"));
            Assert.That(saved.DurationMinutes, Is.EqualTo(35));
            Assert.That(await treatmentService.UpdateTreatmentAsync(999, model), Is.False);
        }

        [Test]
        public async Task HasAppointmentsAsync_ReturnsTrueOnlyWhenBooked()
        {
            TestDbContextFactory.AddAppointment(dbContext, TestDbContextFactory.FutureDate(1, 10), treatmentId: 2);

            Assert.That(await treatmentService.HasAppointmentsAsync(2), Is.True);
            Assert.That(await treatmentService.HasAppointmentsAsync(3), Is.False);
        }

        [Test]
        public async Task DeleteTreatmentAsync_RemovesTreatmentAndReturnsFalseForMissing()
        {
            bool deleted = await treatmentService.DeleteTreatmentAsync(3);

            Assert.That(deleted, Is.True);
            Assert.That(await dbContext.Treatments.AnyAsync(t => t.Id == 3), Is.False);
            Assert.That(await treatmentService.DeleteTreatmentAsync(999), Is.False);
        }
    }
}
