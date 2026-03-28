// Models/LiveQuizParticipant.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class LiveQuizParticipant
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("LiveQuizSession")]
        public int SessionId { get; set; }

        [Required]
        [ForeignKey("User")]
        public string UserId { get; set; }

        public int Score { get; set; } = 0;

        public int CorrectAnswers { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        [DataType(DataType.DateTime)]
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public virtual LiveQuizSession LiveQuizSession { get; set; }
        public virtual ApplicationUser User { get; set; }
    }
}