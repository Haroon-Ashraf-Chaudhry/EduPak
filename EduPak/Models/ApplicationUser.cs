// Models/ApplicationUser.cs
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace EduSpark.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; }

        [Required]
        [MaxLength(50)]
        public string Role { get; set; } = "Student";

        [MaxLength(500)]
        public string AvatarUrl { get; set; } = "";

        [MaxLength(1000)]
        public string Bio { get; set; } = "";

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataType(DataType.DateTime)]
        public DateTime? LastLoginAt { get; set; }

        // Navigation Properties
        public virtual ICollection<Course> CoursesCreated { get; set; }
        public virtual ICollection<Enrollment> Enrollments { get; set; }
        public virtual ICollection<QuizAttempt> QuizAttempts { get; set; }
        public virtual ICollection<Certificate> Certificates { get; set; }
        public virtual ICollection<UserBadge> Badges { get; set; }
        public virtual ICollection<Discussion> Discussions { get; set; }
        public virtual ICollection<Notification> Notifications { get; set; }
    }
}