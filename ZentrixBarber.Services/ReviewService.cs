using Microsoft.EntityFrameworkCore;
using ZentrixBarber.Data;
using ZentrixBarber.Data.Models;
using ZentrixBarber.Data.Models.Enums;
using ZentrixBarber.Services.Interfaces;
using ZentrixBarber.Web.ViewModels.Reviews;

namespace ZentrixBarber.Services
{
    public class ReviewService : IReviewService
    {
        private readonly ApplicationDbContext dbContext;

        public ReviewService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ReviewFormViewModel?> GetReviewFormAsync(int appointmentId, string clientId)
        {
            return await GetReviewableAppointments(clientId)
                .Where(a => a.Id == appointmentId)
                .Select(a => new ReviewFormViewModel
                {
                    BarberName = a.Barber.FullName,
                    TreatmentName = a.Treatment.Name,
                    StartTime = a.StartTime
                })
                .FirstOrDefaultAsync();
        }

        public async Task<bool> CreateReviewAsync(int appointmentId, string clientId, ReviewFormViewModel model)
        {
            bool canReview = await GetReviewableAppointments(clientId)
                .AnyAsync(a => a.Id == appointmentId);

            if (!canReview)
            {
                return false;
            }

            Review review = new Review
            {
                AppointmentId = appointmentId,
                Rating = model.Rating,
                Comment = model.Comment?.Trim(),
                CreatedOn = DateTime.UtcNow
            };

            await dbContext.Reviews.AddAsync(review);
            await dbContext.SaveChangesAsync();

            return true;
        }

        private IQueryable<Appointment> GetReviewableAppointments(string clientId)
        {
            return dbContext.Appointments
                .AsNoTracking()
                .Where(a => a.ClientId == clientId
                         && a.Status == AppointmentStatus.Completed
                         && a.Review == null);
        }
    }
}