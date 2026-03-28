// Models/Lesson.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class Lesson
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Course")]
        public int CourseId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; }

        [Required]
        [MaxLength(20)]
        [RegularExpression("^(Video|Text|PDF|Quiz|Assignment)$", ErrorMessage = "ContentType must be one of: Video, Text, PDF, Quiz, Assignment")]
        public string ContentType { get; set; } // Video, Text, PDF, Quiz, Assignment

        [MaxLength(500)]
        public string ContentUrl { get; set; }

        public string ContentText { get; set; }

        [MaxLength(500)]
        public string ThumbnailUrl { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Order must be at least 1")]
        public int Order { get; set; }

        public int DurationMinutes { get; set; } = 0;

        public bool IsFreePreview { get; set; } = false;

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public virtual Course Course { get; set; }
        public virtual ICollection<Quiz> Quizzes { get; set; }
        public virtual ICollection<UserLessonProgress> UserProgress { get; set; }
        public virtual ICollection<Discussion> Discussions { get; set; }
    }
}