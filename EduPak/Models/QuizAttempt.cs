// Models/QuizAttempt.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class QuizAttempt
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey("User")]
        public string UserId { get; set; }

        [Required]
        [ForeignKey("Quiz")]
        public int QuizId { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? Score { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        public DateTime? FinishedAt { get; set; }

        public int TimeTakenSeconds { get; set; }

        public bool IsPassed { get; set; } = false;

        public int AttemptNumber { get; set; } = 1;

        public bool IsTimeExceeded { get; set; } = false;

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
        public virtual Quiz Quiz { get; set; }
        public virtual ICollection<Answer> Answers { get; set; }
    }
}