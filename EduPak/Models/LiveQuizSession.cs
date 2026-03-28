// Models/LiveQuizSession.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class LiveQuizSession
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Quiz")]
        public int QuizId { get; set; }

        [Required]
        [ForeignKey("Instructor")]
        public string InstructorId { get; set; }

        [Required]
        [MaxLength(50)]
        public string SessionCode { get; set; }

        [MaxLength(200)]
        public string SessionName { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsStarted { get; set; } = false;

        public bool IsEnded { get; set; } = false;

        public int CurrentQuestionIndex { get; set; } = 0;

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        public DateTime? StartedAt { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? EndedAt { get; set; }

        // Navigation Properties
        public virtual Quiz Quiz { get; set; }
        public virtual ApplicationUser Instructor { get; set; }
        public virtual ICollection<LiveQuizParticipant> Participants { get; set; }
    }
}