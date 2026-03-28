using System.ComponentModel.DataAnnotations;
using EduSpark.Models;

namespace EduSpark.ViewModels
{
    // Account ViewModels
    public class LoginViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }

    public class RegisterViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, ErrorMessage = "Password must be at least {2} characters long", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "Full name cannot exceed 100 characters")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Role is required")]
        [Display(Name = "Role")]
        public string Role { get; set; }
    }

    public class ChangePasswordViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "Current password is required")]
        [DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string CurrentPassword { get; set; }

        [Required(ErrorMessage = "New password is required")]
        [StringLength(100, ErrorMessage = "Password must be at least {2} characters long", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }
    }

    public class ProfileViewModel : BaseViewModel
    {
        public string Id { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "Full name cannot exceed 100 characters")]
        public string FullName { get; set; }

        [StringLength(1000, ErrorMessage = "Bio cannot exceed 1000 characters")]
        public string Bio { get; set; }

        [Url(ErrorMessage = "Invalid URL format")]
        public string AvatarUrl { get; set; }

        public string Role { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool EmailConfirmed { get; set; }
    }

    public class DashboardViewModel : BaseViewModel
    {
        public UserProfileViewModel User { get; set; }
        public int EnrolledCoursesCount { get; set; }
        public int CompletedCoursesCount { get; set; }
        public int QuizAttemptsCount { get; set; }
        public int CreatedCoursesCount { get; set; }
        public int TotalEnrollments { get; set; }
        public List<EnrolledCourseViewModel> EnrolledCourses { get; set; } = new List<EnrolledCourseViewModel>();
        public List<CreatedCourseViewModel> CreatedCourses { get; set; } = new List<CreatedCourseViewModel>();
        public List<Enrollment> RecentEnrollments { get; set; } = new List<Enrollment>();
        public List<UserQuizAttemptViewModel> RecentQuizAttempts { get; set; } = new List<UserQuizAttemptViewModel>();
        public List<CertificateViewModel> Certificates { get; set; } = new List<CertificateViewModel>();
        public List<BadgeViewModel> Badges { get; set; } = new List<BadgeViewModel>();
        public decimal AverageQuizScore { get; set; }
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
    }

    public class UserProfileViewModel
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string Bio { get; set; }
        public string AvatarUrl { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class EnrolledCourseViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string InstructorName { get; set; }
        public decimal ProgressPercentage { get; set; }
        public DateTime EnrolledAt { get; set; }
    }

    public class CreatedCourseViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public bool IsPublished { get; set; }
        public int EnrollmentCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class UserQuizAttemptViewModel
    {
        public int Id { get; set; }
        public string QuizTitle { get; set; }
        public decimal? Score { get; set; }
        public bool IsPassed { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public int TimeTakenSeconds { get; set; }
        public Quiz Quiz { get; set; }
    }

    public class CertificateViewModel
    {
        public int Id { get; set; }
        public string CourseTitle { get; set; }
        public string CertificateNumber { get; set; }
        public DateTime IssuedAt { get; set; }
    }

    public class BadgeViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string IconUrl { get; set; }
        public DateTime EarnedAt { get; set; }
    }

    public class ForgotPasswordViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }
    }

    public class ResetPasswordViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, ErrorMessage = "Password must be at least {2} characters long", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }

        public string Code { get; set; }
    }

    public class ExternalLoginViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, ErrorMessage = "Full name cannot exceed 100 characters")]
        public string FullName { get; set; }
    }
}