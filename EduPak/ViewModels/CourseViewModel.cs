using System.ComponentModel.DataAnnotations;

namespace EduSpark.ViewModels
{
    public class CourseViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; }

        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; }

        [StringLength(100, ErrorMessage = "Category cannot exceed 100 characters")]
        public string Category { get; set; }

        [Url(ErrorMessage = "Invalid URL format")]
        public string ImageUrl { get; set; }

        [Range(0, 10000, ErrorMessage = "Price must be between 0 and 10000")]
        public decimal Price { get; set; } = 0;

        public bool IsPublished { get; set; } = false;
        public bool IsFeatured { get; set; } = false;

        [Range(1, 5, ErrorMessage = "Difficulty must be between 1 and 5")]
        public int DifficultyLevel { get; set; } = 1;

        [Range(1, 365, ErrorMessage = "Duration must be between 1 and 365 days")]
        public int DurationDays { get; set; } = 30;

        public List<string> Tags { get; set; } = new List<string>();
    }

    public class CourseDetailsViewModel
    {
        public CourseViewModel Course { get; set; }
        public List<LessonViewModel> Lessons { get; set; }
        public InstructorViewModel Instructor { get; set; }
        public bool IsEnrolled { get; set; }
        public decimal ProgressPercentage { get; set; }
        public List<CourseViewModel> RelatedCourses { get; set; }
    }

    public class InstructorViewModel
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Bio { get; set; }
        public string AvatarUrl { get; set; }
    }

    public class LessonViewModel
    {
        public int Id { get; set; }
        
        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Content type is required")]
        public string ContentType { get; set; } // Video, Text, PDF, Quiz

        [Url(ErrorMessage = "Invalid URL format")]
        public string ContentUrl { get; set; }

        public string ContentText { get; set; }

        [Required(ErrorMessage = "Order is required")]
        [Range(1, 100, ErrorMessage = "Order must be between 1 and 100")]
        public int Order { get; set; }

        [Range(0, 480, ErrorMessage = "Duration must be between 0 and 480 minutes")]
        public int DurationMinutes { get; set; }

        public bool IsFreePreview { get; set; } = false;
        public bool IsCompleted { get; set; } = false;
    }

    public class EnrollmentViewModel
    {
        public int CourseId { get; set; }
        public string UserId { get; set; }
        public DateTime EnrolledAt { get; set; }
        public decimal ProgressPercentage { get; set; }
        public bool IsActive { get; set; }
        public CourseViewModel Course { get; set; }
    }
}