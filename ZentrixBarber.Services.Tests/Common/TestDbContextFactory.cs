using Microsoft.EntityFrameworkCore;
using ZentrixBarber.Data;
using ZentrixBarber.Data.Models;
using ZentrixBarber.Data.Models.Enums;

namespace ZentrixBarber.Services.Tests.Common
{
    public static class TestDbContextFactory
    {
        public const string ClientId = "client-1";
        public const string OtherClientId = "client-2";

        public static ApplicationDbContext Create()
        {
            DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            ApplicationDbContext dbContext = new ApplicationDbContext(options);
            dbContext.Database.EnsureCreated();

            return dbContext;
        }

        public static DateTime FutureDate(int daysFromToday, int hour, int minute = 0)
        {
            return DateTime.Today.AddDays(daysFromToday).AddHours(hour).AddMinutes(minute);
        }

        public static Appointment AddAppointment(
            ApplicationDbContext dbContext,
            DateTime startTime,
            int barberId = 1,
            int treatmentId = 1,
            AppointmentStatus status = AppointmentStatus.Pending,
            string? clientId = ClientId,
            string clientName = "Ivan Petrov",
            string clientPhone = "0888123456")
        {
            Appointment appointment = new Appointment
            {
                ClientName = clientName,
                ClientPhone = clientPhone,
                StartTime = startTime,
                BarberId = barberId,
                TreatmentId = treatmentId,
                Status = status,
                ClientId = clientId,
                CreatedOn = DateTime.UtcNow
            };

            dbContext.Appointments.Add(appointment);
            dbContext.SaveChanges();

            return appointment;
        }
    }
}
