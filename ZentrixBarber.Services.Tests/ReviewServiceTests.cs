using Microsoft.EntityFrameworkCore;
using ZentrixBarber.Data;
using ZentrixBarber.Data.Models;
using ZentrixBarber.Data.Models.Enums;
using ZentrixBarber.Services.Tests.Common;
using ZentrixBarber.Web.ViewModels.Reviews;
using static ZentrixBarber.Services.Tests.Common.TestDbContextFactory;

namespace ZentrixBarber.Services.Tests
{
    [TestFixture]
    public class ReviewServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private ReviewService reviewService = null!;

        [SetUp]
        public void SetUp()
        {
            dbContext = TestDbContextFactory.Create();
            reviewService = new ReviewService(dbContext);
        }

        [TearDown]
        public void TearDown()
        {
            dbContext.Dispose();
        }

        [Test]
        public async Task GetReviewFormAsync_ForOwnCompletedAppointment_ReturnsDetails()
        {
            Appointment appointment = AddAppointment(dbContext, DateTime.Today.AddDays(-1).AddHours(10), status: AppointmentStatus.Completed);

            ReviewFormViewModel? model = await reviewService.GetReviewFormAsync(appointment.Id, ClientId);

            Assert.That(model, Is.Not.Null);
            Assert.That(model!.BarberName, Is.EqualTo("Martin Atanasov"));
            Assert.That(model.TreatmentName, Is.EqualTo("Classic Haircut"));
        }

        [TestCase(AppointmentStatus.Pending)]
        [TestCase(AppointmentStatus.Confirmed)]
        [TestCase(AppointmentStatus.Cancelled)]
        public async Task GetReviewFormAsync_ForNotCompletedAppointment_ReturnsNull(AppointmentStatus status)
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10), status: status);

            Assert.That(await reviewService.GetReviewFormAsync(appointment.Id, ClientId), Is.Null);
        }

        [Test]
        public async Task GetReviewFormAsync_ForAnotherClientsAppointment_ReturnsNull()
        {
            Appointment appointment = AddAppointment(dbContext, DateTime.Today.AddDays(-1).AddHours(10), status: AppointmentStatus.Completed);

            Assert.That(await reviewService.GetReviewFormAsync(appointment.Id, OtherClientId), Is.Null);
        }

        [Test]
        public async Task CreateReviewAsync_SavesReviewOnlyOnce()
        {
            Appointment appointment = AddAppointment(dbContext, DateTime.Today.AddDays(-1).AddHours(10), status: AppointmentStatus.Completed);
            ReviewFormViewModel model = new ReviewFormViewModel { Rating = 4, Comment = "  Nice cut  " };

            bool first = await reviewService.CreateReviewAsync(appointment.Id, ClientId, model);
            bool second = await reviewService.CreateReviewAsync(appointment.Id, ClientId, model);

            Review saved = await dbContext.Reviews.SingleAsync();
            Assert.That(first, Is.True);
            Assert.That(second, Is.False);
            Assert.That(saved.Rating, Is.EqualTo(4));
            Assert.That(saved.Comment, Is.EqualTo("Nice cut"));
        }

        [Test]
        public async Task CreateReviewAsync_ForAnotherClientsAppointment_ReturnsFalse()
        {
            Appointment appointment = AddAppointment(dbContext, DateTime.Today.AddDays(-1).AddHours(10), status: AppointmentStatus.Completed);

            bool created = await reviewService.CreateReviewAsync(appointment.Id, OtherClientId, new ReviewFormViewModel { Rating = 5 });

            Assert.That(created, Is.False);
            Assert.That(await dbContext.Reviews.AnyAsync(), Is.False);
        }
    }
}
