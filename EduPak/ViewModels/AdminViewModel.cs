using System.ComponentModel.DataAnnotations;

namespace EduSpark.ViewModels
{
    // Admin Dashboard ViewModels
    public class AdminDashboardViewModel : BaseViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalCourses { get; set; }
        public int TotalEnrollments { get; set; }
        public int TotalQuizzes { get; set; }
        public List<UserSummaryViewModel> RecentUsers { get; set; } = new List<UserSummaryViewModel>();
        public List<CourseSummaryViewModel> RecentCourses { get; set; } = new List<CourseSummaryViewModel>();
        public UserStatistics UserStats { get; set; } = new UserStatistics();
        public CourseStatistics CourseStats { get; set; } = new CourseStatistics();
        public List<UserGrowthData> UserGrowth { get; set; } = new List<UserGrowthData>();
    }

    public class UserSummaryViewModel
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CourseSummaryViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string InstructorName { get; set; }
        public bool IsPublished { get; set; }
        public DateTime CreatedAt { get; set; }
        public int EnrollmentCount { get; set; }
    }

    public class UserStatistics
    {
        public int TotalStudents { get; set; }
        public int TotalInstructors { get; set; }
        public int TotalAdmins { get; set; }
        public int NewUsersThisMonth { get; set; }
    }

    public class CourseStatistics
    {
        public int TotalCourses { get; set; }
        public int PublishedCourses { get; set; }
        public int TotalEnrollments { get; set; }
        public double AverageEnrollments { get; set; }
    }

    // User Management ViewModels
    public class EditUserViewModel : BaseViewModel
    {
        public string Id { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "Full name cannot exceed 100 characters")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Role is required")]
        public string Role { get; set; }

        [StringLength(1000, ErrorMessage = "Bio cannot exceed 1000 characters")]
        public string Bio { get; set; }

        [Url(ErrorMessage = "Invalid URL format")]
        public string AvatarUrl { get; set; }

        public List<string> UserRoles { get; set; } = new List<string>();
        public List<string> AllRoles { get; set; } = new List<string>();
    }

    // Analytics ViewModels
    public class AnalyticsViewModel : BaseViewModel
    {
        public List<UserGrowthData> UserGrowth { get; set; } = new List<UserGrowthData>();
        public List<CourseEnrollmentData> CourseEnrollments { get; set; } = new List<CourseEnrollmentData>();
        public List<QuizPerformanceData> QuizPerformance { get; set; } = new List<QuizPerformanceData>();
        public List<TopCourse> TopCourses { get; set; } = new List<TopCourse>();
        public List<TopInstructor> TopInstructors { get; set; } = new List<TopInstructor>();
    }

    public class UserGrowthData
    {
        public string Month { get; set; }
        public int UserCount { get; set; }
    }

    public class CourseEnrollmentData
    {
        public string CourseTitle { get; set; }
        public int EnrollmentCount { get; set; }
    }

    public class QuizPerformanceData
    {
        public string QuizTitle { get; set; }
        public decimal AverageScore { get; set; }
        public int AttemptCount { get; set; }
    }

    public class TopCourse
    {
        public string Title { get; set; }
        public string Instructor { get; set; }
        public int EnrollmentCount { get; set; }
        public double Rating { get; set; }
    }

    public class TopInstructor
    {
        public string Name { get; set; }
        public int CourseCount { get; set; }
        public int TotalEnrollments { get; set; }
    }
}