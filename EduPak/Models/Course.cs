// Models/Course.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduSpark.Models
{
    public class Course
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        [MaxLength(100)]
        public string Category { get; set; }

        [Required]
        [ForeignKey("Instructor")]
        public string InstructorId { get; set; }

        [MaxLength(500)]
        public string ImageUrl { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 999999.99)]
        public decimal Price { get; set; } = 0;

        public bool IsPublished { get; set; } = false;

        public bool IsFeatured { get; set; } = false;

        public int DurationDays { get; set; } = 30;

        [Range(1, 5)]
        public int DifficultyLevel { get; set; } = 1;

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public virtual ApplicationUser Instructor { get; set; }
        public virtual ICollection<Lesson> Lessons { get; set; }
        public virtual ICollection<Enrollment> Enrollments { get; set; }
        public virtual ICollection<Certificate> Certificates { get; set; }
        public virtual ICollection<Discussion> Discussions { get; set; }
        public virtual ICollection<CourseTag> CourseTags { get; set; }
    }
}