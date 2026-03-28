using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;

namespace EduSpark.Services
{
    public interface IAnalyticsService
    {
        Task<DashboardAnalytics> GetDashboardAnalyticsAsync();
        Task<List<UserGrowthData>> GetUserGrowthDataAsync(DateTime startDate, DateTime endDate);
        Task<List<CourseEnrollmentData>> GetCourseEnrollmentDataAsync();
        Task<List<QuizPerformanceData>> GetQuizPerformanceDataAsync();
        Task<InstructorAnalytics> GetInstructorAnalyticsAsync(string instructorId);
    }

    public class AnalyticsService : IAnalyticsService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AnalyticsService> _logger;

        public AnalyticsService(ApplicationDbContext context, ILogger<AnalyticsService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<DashboardAnalytics> GetDashboardAnalyticsAsync()
        {
            try
            {
                var totalUsers = await _context.Users.CountAsync();
                var totalCourses = await _context.Courses.CountAsync();
                var totalEnrollments = await _context.Enrollments.CountAsync();
                var totalQuizzes = await _context.Quizzes.CountAsync();

                var recentUsers = await _context.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(10)
                    .ToListAsync();

                var recentCourses = await _context.Courses
                    .Include(c => c.Instructor)
                    .OrderByDescending(c => c.CreatedAt)
                    .Take(10)
                    .ToListAsync();

                var userGrowth = await GetUserGrowthDataAsync(
                    DateTime.UtcNow.AddDays(-30), 
                    DateTime.UtcNow);

                return new DashboardAnalytics
                {
                    TotalUsers = totalUsers,
                    TotalCourses = totalCourses,
                    TotalEnrollments = totalEnrollments,
                    TotalQuizzes = totalQuizzes,
                    RecentUsers = recentUsers,
                    RecentCourses = recentCourses,
                    UserGrowthData = userGrowth
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting dashboard analytics");
                throw;
            }
        }

        public async Task<List<UserGrowthData>> GetUserGrowthDataAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                var users = await _context.Users
                    .Where(u => u.CreatedAt >= startDate && u.CreatedAt <= endDate)
                    .GroupBy(u => new { u.CreatedAt.Year, u.CreatedAt.Month })
                    .Select(g => new UserGrowthData
                    {
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        UserCount = g.Count()
                    })
                    .OrderBy(g => g.Year)
                    .ThenBy(g => g.Month)
                    .ToListAsync();

                return users;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user growth data");
                throw;
            }
        }

        public async Task<List<CourseEnrollmentData>> GetCourseEnrollmentDataAsync()
        {
            try
            {
                return await _context.Courses
                    .Include(c => c.Enrollments)
                    .OrderByDescending(c => c.Enrollments.Count)
                    .Take(10)
                    .Select(c => new CourseEnrollmentData
                    {
                        CourseId = c.Id,
                        CourseTitle = c.Title,
                        EnrollmentCount = c.Enrollments.Count,
                        Category = c.Category
                    })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting course enrollment data");
                throw;
            }
        }

        public async Task<List<QuizPerformanceData>> GetQuizPerformanceDataAsync()
        {
            try
            {
                return await _context.Quizzes
                    .Include(q => q.QuizAttempts)
                    .Where(q => q.QuizAttempts.Any())
                    .OrderByDescending(q => q.QuizAttempts.Count)
                    .Take(10)
                    .Select(q => new QuizPerformanceData
                    {
                        QuizId = q.Id,
                        QuizTitle = q.Title,
                        AverageScore = q.QuizAttempts.Average(qa => qa.Score) ?? 0,
                        AttemptCount = q.QuizAttempts.Count,
                        PassRate = (q.QuizAttempts.Count(qa => qa.IsPassed) / (decimal)q.QuizAttempts.Count) * 100
                    })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting quiz performance data");
                throw;
            }
        }

        public async Task<InstructorAnalytics> GetInstructorAnalyticsAsync(string instructorId)
        {
            try
            {
                var courses = await _context.Courses
                    .Where(c => c.InstructorId == instructorId)
                    .Include(c => c.Enrollments)
                    .ToListAsync();

                var totalEnrollments = courses.Sum(c => c.Enrollments.Count);
                var totalRevenue = courses.Sum(c => c.Enrollments.Count * c.Price);
                var averageRating = 4.5m; // This would come from a reviews table

                var coursePerformance = courses.Select(c => new CoursePerformance
                {
                    CourseId = c.Id,
                    CourseTitle = c.Title,
                    EnrollmentCount = c.Enrollments.Count,
                    Revenue = c.Enrollments.Count * c.Price
                }).ToList();

                return new InstructorAnalytics
                {
                    TotalCourses = courses.Count,
                    TotalEnrollments = totalEnrollments,
                    TotalRevenue = totalRevenue,
                    AverageRating = averageRating,
                    CoursePerformance = coursePerformance
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting instructor analytics");
                throw;
            }
        }
    }

    public class DashboardAnalytics
    {
        public int TotalUsers { get; set; }
        public int TotalCourses { get; set; }
        public int TotalEnrollments { get; set; }
        public int TotalQuizzes { get; set; }
        public List<ApplicationUser> RecentUsers { get; set; }
        public List<Course> RecentCourses { get; set; }
        public List<UserGrowthData> UserGrowthData { get; set; }
    }

    public class UserGrowthData
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int UserCount { get; set; }
    }

    public class CourseEnrollmentData
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; }
        public int EnrollmentCount { get; set; }
        public string Category { get; set; }
    }

    public class QuizPerformanceData
    {
        public int QuizId { get; set; }
        public string QuizTitle { get; set; }
        public decimal AverageScore { get; set; }
        public int AttemptCount { get; set; }
        public decimal PassRate { get; set; }
    }

    public class InstructorAnalytics
    {
        public int TotalCourses { get; set; }
        public int TotalEnrollments { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageRating { get; set; }
        public List<CoursePerformance> CoursePerformance { get; set; }
    }

    public class CoursePerformance
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; }
        public int EnrollmentCount { get; set; }
        public decimal Revenue { get; set; }
    }
}