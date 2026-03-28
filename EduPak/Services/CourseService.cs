using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;

namespace EduSpark.Services
{
    public interface ICourseService
    {
        Task<List<Course>> GetPublishedCoursesAsync(string category = null, string search = null);
        Task<Course> GetCourseWithDetailsAsync(int id);
        Task<bool> EnrollUserAsync(string userId, int courseId);
        Task<List<Enrollment>> GetUserEnrollmentsAsync(string userId);
        Task<decimal> GetCourseProgressAsync(string userId, int courseId);
        Task<bool> CreateCourseAsync(Course course);
        Task<bool> UpdateCourseAsync(Course course);
    }

    public class CourseService : ICourseService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CourseService> _logger;

        public CourseService(ApplicationDbContext context, ILogger<CourseService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<Course>> GetPublishedCoursesAsync(string category = null, string search = null)
        {
            try
            {
                var query = _context.Courses
                    .Where(c => c.IsPublished)
                    .Include(c => c.Instructor)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(category))
                {
                    query = query.Where(c => c.Category == category);
                }

                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(c => 
                        c.Title.Contains(search) || 
                        c.Description.Contains(search) ||
                        c.Category.Contains(search));
                }

                return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting published courses");
                throw;
            }
        }

        public async Task<Course> GetCourseWithDetailsAsync(int id)
        {
            try
            {
                return await _context.Courses
                    .Include(c => c.Instructor)
                    .Include(c => c.Lessons.OrderBy(l => l.Order))
                    .Include(c => c.CourseTags)
                    .FirstOrDefaultAsync(c => c.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting course with details");
                throw;
            }
        }

        public async Task<bool> EnrollUserAsync(string userId, int courseId)
        {
            try
            {
                // Check if already enrolled
                var existingEnrollment = await _context.Enrollments
                    .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);

                if (existingEnrollment != null)
                    return false;

                var enrollment = new Enrollment
                {
                    UserId = userId,
                    CourseId = courseId,
                    EnrolledAt = DateTime.UtcNow,
                    IsActive = true
                };

                _context.Enrollments.Add(enrollment);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {UserId} enrolled in course {CourseId}", userId, courseId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enrolling user in course");
                return false;
            }
        }

        public async Task<List<Enrollment>> GetUserEnrollmentsAsync(string userId)
        {
            try
            {
                return await _context.Enrollments
                    .Where(e => e.UserId == userId && e.IsActive)
                    .Include(e => e.Course)
                    .ThenInclude(c => c.Instructor)
                    .OrderByDescending(e => e.EnrolledAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user enrollments");
                throw;
            }
        }

        public async Task<decimal> GetCourseProgressAsync(string userId, int courseId)
        {
            try
            {
                var completedLessons = await _context.UserLessonProgress
                    .CountAsync(ulp => ulp.UserId == userId && 
                                      ulp.Lesson.CourseId == courseId && 
                                      ulp.IsCompleted);

                var totalLessons = await _context.Lessons
                    .CountAsync(l => l.CourseId == courseId);

                return totalLessons > 0 ? (decimal)completedLessons / totalLessons * 100 : 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting course progress");
                return 0;
            }
        }

        public async Task<bool> CreateCourseAsync(Course course)
        {
            try
            {
                course.CreatedAt = DateTime.UtcNow;
                course.UpdatedAt = DateTime.UtcNow;

                _context.Courses.Add(course);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Course {CourseId} created", course.Id);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating course");
                return false;
            }
        }

        public async Task<bool> UpdateCourseAsync(Course course)
        {
            try
            {
                var existingCourse = await _context.Courses.FindAsync(course.Id);
                if (existingCourse == null)
                    return false;

                existingCourse.Title = course.Title;
                existingCourse.Description = course.Description;
                existingCourse.Category = course.Category;
                existingCourse.ImageUrl = course.ImageUrl;
                existingCourse.Price = course.Price;
                existingCourse.IsPublished = course.IsPublished;
                existingCourse.IsFeatured = course.IsFeatured;
                existingCourse.DifficultyLevel = course.DifficultyLevel;
                existingCourse.DurationDays = course.DurationDays;
                existingCourse.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Course {CourseId} updated", course.Id);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating course");
                return false;
            }
        }
    }
}