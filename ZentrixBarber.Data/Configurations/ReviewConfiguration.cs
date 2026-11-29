using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ZentrixBarber.Data.Models;
using static ZentrixBarber.Common.EntityValidationConstants.Review;

namespace ZentrixBarber.Data.Configurations
{
    public class ReviewConfiguration : IEntityTypeConfiguration<Review>
    {
        public void Configure(EntityTypeBuilder<Review> entity)
        {
            entity.HasOne(r => r.Appointment)
                .WithOne(a => a.Review)
                .HasForeignKey<Review>(r => r.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => r.AppointmentId)
                .IsUnique();

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Reviews_Rating",
                $"[Rating] BETWEEN {RatingMin} AND {RatingMax}"));
        }
    }
}