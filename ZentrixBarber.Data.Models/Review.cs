using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static ZentrixBarber.Common.EntityValidationConstants.Review;

namespace ZentrixBarber.Data.Models
{
    public class Review
    {
        [Key]
        public int Id { get; set; }

        [Comment("Rating from 1 to 5 stars")]
        public int Rating { get; set; }

        [MaxLength(CommentMaxLength)]
        public string? Comment { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        [Comment("Identifier of the reviewed appointment")]
        public int AppointmentId { get; set; }

        [ForeignKey(nameof(AppointmentId))]
        public virtual Appointment Appointment { get; set; } = null!;
    }
}