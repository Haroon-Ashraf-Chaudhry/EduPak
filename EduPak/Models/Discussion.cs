// Models/Discussion.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class Discussion
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [ForeignKey("User")]
        public string UserId { get; set; }

        [ForeignKey("Course")]
        public int? CourseId { get; set; }

        [ForeignKey("Lesson")]
        public int? LessonId { get; set; }

        [Required]
        public string Message { get; set; }

        [ForeignKey("ParentDiscussion")]
        public int? ParentId { get; set; }

        public bool IsPinned { get; set; } = false;

        public bool IsResolved { get; set; } = false;

        public int Upvotes { get; set; } = 0;

        public int Downvotes { get; set; } = 0;

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
        public virtual Course Course { get; set; }
        public virtual Lesson Lesson { get; set; }
        public virtual Discussion ParentDiscussion { get; set; }
        public virtual ICollection<Discussion> Replies { get; set; }
    }
}