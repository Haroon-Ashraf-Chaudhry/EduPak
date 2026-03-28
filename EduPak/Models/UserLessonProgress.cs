// Models/UserLessonProgress.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class UserLessonProgress
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey("User")]
        public string UserId { get; set; }

        [Required]
        [ForeignKey("Lesson")]
        public int LessonId { get; set; }

        public bool IsCompleted { get; set; } = false;

        public bool IsStarted { get; set; } = false;

        public int TimeSpentSeconds { get; set; } = 0;

        [DataType(DataType.DateTime)]
        public DateTime? StartedAt { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? CompletedAt { get; set; }

        public int LastPositionSeconds { get; set; } = 0;

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
        public virtual Lesson Lesson { get; set; }
    }
}