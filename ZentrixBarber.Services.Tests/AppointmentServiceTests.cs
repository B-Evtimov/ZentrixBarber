using Microsoft.EntityFrameworkCore;
using ZentrixBarber.Data;
using ZentrixBarber.Data.Models;
using ZentrixBarber.Data.Models.Enums;
using ZentrixBarber.Services.Tests.Common;
using ZentrixBarber.Web.ViewModels.Appointments;
using static ZentrixBarber.Common.ValidationMessages;
using static ZentrixBarber.Services.Tests.Common.TestDbContextFactory;

namespace ZentrixBarber.Services.Tests
{
    [TestFixture]
    public class AppointmentServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private AppointmentService appointmentService = null!;

        [SetUp]
        public void SetUp()
        {
            dbContext = TestDbContextFactory.Create();
            appointmentService = new AppointmentService(dbContext);
        }

        [TearDown]
        public void TearDown()
        {
            dbContext.Dispose();
        }

        private static AppointmentFormViewModel CreateForm(DateTime startTime, int barberId = 1, int treatmentId = 1)
        {
            return new AppointmentFormViewModel
            {
                ClientName = "  Ivan Petrov ",
                ClientPhone = " 0888123456 ",
                ClientEmail = " ivan@example.com ",
                StartTime = startTime,
                BarberId = barberId,
                TreatmentId = treatmentId,
                Notes = " Short on top "
            };
        }

        // Admin list: filters and pagination

        [Test]
        public async Task GetFilteredAppointmentsAsync_WithoutFilters_ReturnsOnlyUpcomingOrderedByTime()
        {
            AddAppointment(dbContext, FutureDate(2, 10));
            AddAppointment(dbContext, FutureDate(1, 10));
            AddAppointment(dbContext, DateTime.Today.AddDays(-1).AddHours(10));

            AdminAppointmentsViewModel result = await appointmentService.GetFilteredAppointmentsAsync(new AppointmentFilterViewModel(), 1);
            List<AppointmentIndexViewModel> appointments = result.Appointments.ToList();

            Assert.That(appointments.Count, Is.EqualTo(2));
            Assert.That(appointments[0].StartTime, Is.LessThan(appointments[1].StartTime));
        }

        [Test]
        public async Task GetFilteredAppointmentsAsync_ByDate_ReturnsOnlyThatDayIncludingPast()
        {
            DateTime yesterday = DateTime.Today.AddDays(-1);
            AddAppointment(dbContext, yesterday.AddHours(10));
            AddAppointment(dbContext, FutureDate(1, 10));

            AppointmentFilterViewModel filter = new AppointmentFilterViewModel { Date = yesterday };
            AdminAppointmentsViewModel result = await appointmentService.GetFilteredAppointmentsAsync(filter, 1);

            Assert.That(result.Appointments.Single().StartTime.Date, Is.EqualTo(yesterday));
        }

        [Test]
        public async Task GetFilteredAppointmentsAsync_ByStatus_ReturnsOnlyThatStatus()
        {
            AddAppointment(dbContext, FutureDate(1, 10), status: AppointmentStatus.Confirmed);
            AddAppointment(dbContext, FutureDate(1, 12));

            AppointmentFilterViewModel filter = new AppointmentFilterViewModel { Status = AppointmentStatus.Confirmed };
            AdminAppointmentsViewModel result = await appointmentService.GetFilteredAppointmentsAsync(filter, 1);

            Assert.That(result.Appointments.Single().Status, Is.EqualTo(AppointmentStatus.Confirmed));
        }

        [Test]
        public async Task GetFilteredAppointmentsAsync_BySearchTerm_MatchesNameOrPhoneAndTrimsTerm()
        {
            AddAppointment(dbContext, FutureDate(1, 10), clientName: "Georgi Ivanov", clientPhone: "0899000111");
            AddAppointment(dbContext, FutureDate(1, 12), clientName: "Maria Petrova", clientPhone: "0877555666");

            AppointmentFilterViewModel byName = new AppointmentFilterViewModel { SearchTerm = "  Georgi " };
            AppointmentFilterViewModel byPhone = new AppointmentFilterViewModel { SearchTerm = "555" };

            AdminAppointmentsViewModel nameResult = await appointmentService.GetFilteredAppointmentsAsync(byName, 1);
            AdminAppointmentsViewModel phoneResult = await appointmentService.GetFilteredAppointmentsAsync(byPhone, 1);

            Assert.That(nameResult.Filter.SearchTerm, Is.EqualTo("Georgi"));
            Assert.That(nameResult.Appointments.Single().ClientName, Is.EqualTo("Georgi Ivanov"));
            Assert.That(phoneResult.Appointments.Single().ClientName, Is.EqualTo("Maria Petrova"));
        }

        [Test]
        public async Task GetFilteredAppointmentsAsync_TruncatesVeryLongSearchTerm()
        {
            AppointmentFilterViewModel filter = new AppointmentFilterViewModel { SearchTerm = new string('a', 80) };

            AdminAppointmentsViewModel result = await appointmentService.GetFilteredAppointmentsAsync(filter, 1);

            Assert.That(result.Filter.SearchTerm!.Length, Is.EqualTo(50));
            Assert.That(result.Appointments, Is.Empty);
        }

        [Test]
        public async Task GetFilteredAppointmentsAsync_SplitsResultsIntoPages()
        {
            for (int i = 0; i < 12; i++)
            {
                AddAppointment(dbContext, FutureDate(1 + i, 10));
            }

            AdminAppointmentsViewModel secondPage = await appointmentService.GetFilteredAppointmentsAsync(new AppointmentFilterViewModel(), 2);

            Assert.That(secondPage.Appointments.Count(), Is.EqualTo(2));
            Assert.That(secondPage.Appointments.TotalCount, Is.EqualTo(12));
            Assert.That(secondPage.Appointments.TotalPages, Is.EqualTo(2));
            Assert.That(secondPage.Appointments.HasPreviousPage, Is.True);
            Assert.That(secondPage.Appointments.HasNextPage, Is.False);
        }

        // Client appointments

        [Test]
        public async Task GetClientAppointmentsAsync_ReturnsOnlyOwnAppointmentsWithReviewFlag()
        {
            Appointment reviewed = AddAppointment(dbContext, DateTime.Today.AddDays(-2).AddHours(10), status: AppointmentStatus.Completed);
            AddAppointment(dbContext, FutureDate(1, 10));
            AddAppointment(dbContext, FutureDate(1, 12), clientId: OtherClientId);
            dbContext.Reviews.Add(new Review { AppointmentId = reviewed.Id, Rating = 5 });
            await dbContext.SaveChangesAsync();

            List<AppointmentIndexViewModel> result = (await appointmentService.GetClientAppointmentsAsync(ClientId)).ToList();

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result.Single(a => a.Id == reviewed.Id).HasReview, Is.True);
            Assert.That(result[0].StartTime, Is.GreaterThan(result[1].StartTime));
        }

        [Test]
        public async Task CancelClientAppointmentAsync_ForOwnUpcomingAppointment_CancelsIt()
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10), status: AppointmentStatus.Confirmed);

            bool cancelled = await appointmentService.CancelClientAppointmentAsync(appointment.Id, ClientId);

            Assert.That(cancelled, Is.True);
            Assert.That(appointment.Status, Is.EqualTo(AppointmentStatus.Cancelled));
        }

        [Test]
        public async Task CancelClientAppointmentAsync_ForAnotherClient_ReturnsFalse()
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10));

            bool cancelled = await appointmentService.CancelClientAppointmentAsync(appointment.Id, OtherClientId);

            Assert.That(cancelled, Is.False);
            Assert.That(appointment.Status, Is.EqualTo(AppointmentStatus.Pending));
        }

        [Test]
        public async Task CancelClientAppointmentAsync_ForCompletedOrPastAppointment_ReturnsFalse()
        {
            Appointment completed = AddAppointment(dbContext, FutureDate(1, 10), status: AppointmentStatus.Completed);
            Appointment past = AddAppointment(dbContext, DateTime.Today.AddDays(-1).AddHours(10));

            Assert.That(await appointmentService.CancelClientAppointmentAsync(completed.Id, ClientId), Is.False);
            Assert.That(await appointmentService.CancelClientAppointmentAsync(past.Id, ClientId), Is.False);
            Assert.That(await appointmentService.CancelClientAppointmentAsync(999, ClientId), Is.False);
        }

        // Details, edit form and status

        [Test]
        public async Task GetAppointmentDetailsAsync_ReturnsDetailsOrNull()
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10), treatmentId: 6);

            AppointmentDetailsViewModel? details = await appointmentService.GetAppointmentDetailsAsync(appointment.Id);

            Assert.That(details!.TreatmentName, Is.EqualTo("Haircut & Beard"));
            Assert.That(details.BarberName, Is.EqualTo("Martin Atanasov"));
            Assert.That(details.EndTime, Is.EqualTo(details.StartTime.AddMinutes(60)));
            Assert.That(await appointmentService.GetAppointmentDetailsAsync(999), Is.Null);
        }

        [Test]
        public async Task GetAppointmentForEditAsync_ReturnsFormWithSelectListsOrNull()
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10), barberId: 2, treatmentId: 3);

            AppointmentFormViewModel? model = await appointmentService.GetAppointmentForEditAsync(appointment.Id);

            Assert.That(model!.BarberId, Is.EqualTo(2));
            Assert.That(model.TreatmentId, Is.EqualTo(3));
            Assert.That(model.Barbers.Count(), Is.EqualTo(3));
            Assert.That(model.Treatments.Count(), Is.EqualTo(6));
            Assert.That(await appointmentService.GetAppointmentForEditAsync(999), Is.Null);
        }

        [Test]
        public async Task GetAppointmentStatusAsync_ReturnsStatusOrNull()
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10), status: AppointmentStatus.Confirmed);

            Assert.That(await appointmentService.GetAppointmentStatusAsync(appointment.Id), Is.EqualTo(AppointmentStatus.Confirmed));
            Assert.That(await appointmentService.GetAppointmentStatusAsync(999), Is.Null);
        }

        [Test]
        public async Task PopulateSelectListsAsync_ShowsOnlyActiveBarbers()
        {
            Barber barber = await dbContext.Barbers.FirstAsync(b => b.Id == 2);
            barber.IsActive = false;
            await dbContext.SaveChangesAsync();
            AppointmentFormViewModel model = new AppointmentFormViewModel();

            await appointmentService.PopulateSelectListsAsync(model);

            Assert.That(model.Barbers.Select(b => b.Value), Is.EquivalentTo(new[] { "1", "3" }));
            Assert.That(model.Treatments.Count(), Is.EqualTo(6));
        }

        // Booking validation

        [Test]
        public async Task ValidateBookingAsync_ForValidBooking_ReturnsNull()
        {
            var result = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, 10)));

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task ValidateBookingAsync_ForPastDate_ReturnsPastDateError()
        {
            var result = await appointmentService.ValidateBookingAsync(CreateForm(DateTime.Now.AddHours(-1)));

            Assert.That(result!.Value.PropertyName, Is.EqualTo(nameof(AppointmentFormViewModel.StartTime)));
            Assert.That(result.Value.ErrorMessage, Is.EqualTo(PastDateMessage));
        }

        [Test]
        public async Task ValidateBookingAsync_ForMissingTreatment_ReturnsTreatmentNotFoundError()
        {
            var result = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, 10), treatmentId: 999));

            Assert.That(result!.Value.ErrorMessage, Is.EqualTo(TreatmentNotFoundMessage));
        }

        [Test]
        public async Task ValidateBookingAsync_WhenBarberDoesNotOfferTreatment_ReturnsError()
        {
            // Lazar (3) does not offer Skin Fade (2)
            var result = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, 10), barberId: 3, treatmentId: 2));

            Assert.That(result!.Value.PropertyName, Is.EqualTo(nameof(AppointmentFormViewModel.TreatmentId)));
            Assert.That(result.Value.ErrorMessage, Is.EqualTo(BarberDoesNotOfferTreatmentMessage));
        }

        [Test]
        public async Task ValidateBookingAsync_WhenBarberIsInactive_ReturnsError()
        {
            Barber barber = await dbContext.Barbers.FirstAsync(b => b.Id == 1);
            barber.IsActive = false;
            await dbContext.SaveChangesAsync();

            var result = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, 10)));

            Assert.That(result!.Value.ErrorMessage, Is.EqualTo(BarberDoesNotOfferTreatmentMessage));
        }

        [TestCase(8, 30)]
        [TestCase(19, 45)]
        public async Task ValidateBookingAsync_OutsideWorkingHours_ReturnsError(int hour, int minute)
        {
            var result = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, hour, minute)));

            Assert.That(result!.Value.ErrorMessage, Is.EqualTo(OutsideWorkingHoursMessage));
        }

        [Test]
        public async Task ValidateBookingAsync_WhenBarberIsBusy_ReturnsError()
        {
            AddAppointment(dbContext, FutureDate(1, 10));

            var result = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, 10, 15)));

            Assert.That(result!.Value.ErrorMessage, Is.EqualTo(BarberBusyMessage));
        }

        [Test]
        public async Task ValidateBookingAsync_IgnoresCancelledAndExcludedAppointments()
        {
            AddAppointment(dbContext, FutureDate(1, 10), status: AppointmentStatus.Cancelled);
            Appointment existing = AddAppointment(dbContext, FutureDate(1, 12));

            var cancelledSlot = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, 10)));
            var ownSlot = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, 12)), existing.Id);

            Assert.That(cancelledSlot, Is.Null);
            Assert.That(ownSlot, Is.Null);
        }

        [Test]
        public async Task ValidateBookingAsync_AllowsBookingRightAfterAnotherAppointment()
        {
            AddAppointment(dbContext, FutureDate(1, 10));

            var result = await appointmentService.ValidateBookingAsync(CreateForm(FutureDate(1, 10, 30)));

            Assert.That(result, Is.Null);
        }

        // Create, update, status change and delete

        [Test]
        public async Task CreateAppointmentAsync_SavesPendingAppointmentForClient()
        {
            await appointmentService.CreateAppointmentAsync(CreateForm(FutureDate(1, 10)), ClientId);

            Appointment saved = await dbContext.Appointments.SingleAsync();
            Assert.That(saved.ClientName, Is.EqualTo("Ivan Petrov"));
            Assert.That(saved.ClientEmail, Is.EqualTo("ivan@example.com"));
            Assert.That(saved.Notes, Is.EqualTo("Short on top"));
            Assert.That(saved.Status, Is.EqualTo(AppointmentStatus.Pending));
            Assert.That(saved.ClientId, Is.EqualTo(ClientId));
        }

        [Test]
        public async Task UpdateAppointmentAsync_ChangesAppointmentData()
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10));
            AppointmentFormViewModel model = CreateForm(FutureDate(2, 14), barberId: 2, treatmentId: 3);
            model.ClientName = "Petar Ivanov";

            await appointmentService.UpdateAppointmentAsync(appointment.Id, model);

            Assert.That(appointment.ClientName, Is.EqualTo("Petar Ivanov"));
            Assert.That(appointment.StartTime, Is.EqualTo(FutureDate(2, 14)));
            Assert.That(appointment.BarberId, Is.EqualTo(2));
            Assert.That(appointment.TreatmentId, Is.EqualTo(3));
        }

        [Test]
        public async Task ChangeStatusAsync_UpdatesStatus()
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10));

            await appointmentService.ChangeStatusAsync(appointment.Id, AppointmentStatus.Confirmed);

            Assert.That(appointment.Status, Is.EqualTo(AppointmentStatus.Confirmed));
        }

        [Test]
        public async Task DeleteAppointmentAsync_RemovesAppointment()
        {
            Appointment appointment = AddAppointment(dbContext, FutureDate(1, 10));

            await appointmentService.DeleteAppointmentAsync(appointment.Id);

            Assert.That(await dbContext.Appointments.AnyAsync(), Is.False);
        }

        // Business rules

        [TestCase(AppointmentStatus.Pending, true)]
        [TestCase(AppointmentStatus.Confirmed, true)]
        [TestCase(AppointmentStatus.Completed, false)]
        [TestCase(AppointmentStatus.Cancelled, false)]
        public void CanBeEdited_ReturnsExpectedResult(AppointmentStatus status, bool expected)
        {
            Assert.That(appointmentService.CanBeEdited(status), Is.EqualTo(expected));
        }

        [TestCase(AppointmentStatus.Pending, AppointmentStatus.Confirmed, true)]
        [TestCase(AppointmentStatus.Pending, AppointmentStatus.Cancelled, true)]
        [TestCase(AppointmentStatus.Confirmed, AppointmentStatus.Completed, true)]
        [TestCase(AppointmentStatus.Confirmed, AppointmentStatus.Cancelled, true)]
        [TestCase(AppointmentStatus.Pending, AppointmentStatus.Completed, false)]
        [TestCase(AppointmentStatus.Completed, AppointmentStatus.Cancelled, false)]
        [TestCase(AppointmentStatus.Cancelled, AppointmentStatus.Confirmed, false)]
        public void IsValidStatusTransition_ReturnsExpectedResult(AppointmentStatus current, AppointmentStatus next, bool expected)
        {
            Assert.That(appointmentService.IsValidStatusTransition(current, next), Is.EqualTo(expected));
        }
    }
}
