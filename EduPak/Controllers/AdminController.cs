using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;
using EduSpark.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace EduSpark.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<AdminController> logger)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
        }

        // GET: /Admin/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var model = new EduSpark.ViewModels.AdminDashboardViewModel
                {
                    TotalUsers = await _userManager.Users.CountAsync(),
                    TotalCourses = await _context.Courses.CountAsync(),
                    TotalEnrollments = await _context.Enrollments.CountAsync(),
                    TotalQuizzes = await _context.Quizzes.CountAsync(),
                    RecentUsers = (await _userManager.Users
                        .OrderByDescending(u => u.CreatedAt)
                        .Take(10)
                        .ToListAsync())
                        .Select(u => new EduSpark.ViewModels.UserSummaryViewModel
                        {
                            Id = u.Id,
                            Email = u.Email,
                            FullName = u.FullName,
                            Role = u.Role,
                            CreatedAt = u.CreatedAt
                        })
                        .ToList(),
                    RecentCourses = (await _context.Courses
                        .Include(c => c.Instructor)
                        .OrderByDescending(c => c.CreatedAt)
                        .Take(10)
                        .ToListAsync())
                        .Select(c => new EduSpark.ViewModels.CourseSummaryViewModel
                        {
                            Id = c.Id,
                            Title = c.Title,
                            InstructorName = c.Instructor?.FullName ?? "Unknown",
                            CreatedAt = c.CreatedAt,
                            IsPublished = c.IsPublished,
                            EnrollmentCount = c.Enrollments.Count
                        })
                        .ToList(),
                    UserStats = await GetUserStatisticsAsync(),
                    CourseStats = await GetCourseStatisticsAsync()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard");
                TempData["ErrorMessage"] = "Error loading dashboard.";
                return View(new EduSpark.ViewModels.AdminDashboardViewModel());
            }
        }

        // GET: /Admin/Users
        public async Task<IActionResult> Users(string search = null, string role = null, int page = 1)
        {
            try
            {
                var query = _userManager.Users.AsQueryable();

                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(u => 
                        u.FullName.Contains(search) || 
                        u.Email.Contains(search) ||
                        u.UserName.Contains(search));
                }

                if (!string.IsNullOrEmpty(role))
                {
                    var usersInRole = await _userManager.GetUsersInRoleAsync(role);
                    var userIds = usersInRole.Select(u => u.Id);
                    query = query.Where(u => userIds.Contains(u.Id));
                }

                var pageSize = 20;
                var totalUsers = await query.CountAsync();
                var users = await query
                    .OrderBy(u => u.FullName)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                // Get roles for each user
                var userRoles = new Dictionary<string, List<string>>();
                foreach (var user in users)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    userRoles[user.Id] = roles.ToList();
                }

                ViewBag.UserRoles = userRoles;
                ViewBag.AllRoles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();
                ViewBag.SelectedRole = role;
                ViewBag.SearchTerm = search;
                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = (int)Math.Ceiling(totalUsers / (double)pageSize);

                return View(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users");
                TempData["ErrorMessage"] = "Error loading users.";
                return View(new List<ApplicationUser>());
            }
        }

        // GET: /Admin/EditUser/{id}
        public async Task<IActionResult> EditUser(string id)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction(nameof(Users));
                }

                var userRoles = await _userManager.GetRolesAsync(user);
                var allRoles = await _roleManager.Roles.ToListAsync();

                var model = new EduSpark.ViewModels.EditUserViewModel
                {
                    Id = user.Id,
                    Email = user.Email,
                    FullName = user.FullName,
                    Role = user.Role,
                    Bio = user.Bio,
                    AvatarUrl = user.AvatarUrl,
                    UserRoles = userRoles.ToList(),
                    AllRoles = allRoles.Select(r => r.Name).ToList()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user for edit");
                TempData["ErrorMessage"] = "Error loading user.";
                return RedirectToAction(nameof(Users));
            }
        }

        // POST: /Admin/EditUser/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(string id, EduSpark.ViewModels.EditUserViewModel model)
        {
            try
            {
                if (id != model.Id)
                {
                    TempData["ErrorMessage"] = "User ID mismatch.";
                    return RedirectToAction(nameof(Users));
                }

                var user = await _userManager.FindByIdAsync(id);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction(nameof(Users));
                }

                // Update user properties
                user.FullName = model.FullName;
                user.Role = model.Role;
                user.Bio = model.Bio;
                user.AvatarUrl = model.AvatarUrl;

                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    foreach (var error in updateResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }

                // Update roles
                var currentRoles = await _userManager.GetRolesAsync(user);
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeResult.Succeeded)
                {
                    foreach (var error in removeResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }

                var addResult = await _userManager.AddToRoleAsync(user, model.Role);
                if (!addResult.Succeeded)
                {
                    foreach (var error in addResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }

                TempData["SuccessMessage"] = "User updated successfully!";
                return RedirectToAction(nameof(Users));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user");
                TempData["ErrorMessage"] = "Error updating user.";
                return View(model);
            }
        }

        // POST: /Admin/DeleteUser/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction(nameof(Users));
                }

                // Check if trying to delete self
                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (user.Id == currentUserId)
                {
                    TempData["ErrorMessage"] = "You cannot delete your own account.";
                    return RedirectToAction(nameof(Users));
                }

                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                {
                    _logger.LogInformation("User {UserId} deleted by admin {AdminId}", id, currentUserId);
                    TempData["SuccessMessage"] = "User deleted successfully!";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error deleting user.";
                }

                return RedirectToAction(nameof(Users));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user");
                TempData["ErrorMessage"] = "Error deleting user.";
                return RedirectToAction(nameof(Users));
            }
        }

        // GET: /Admin/Analytics
        public async Task<IActionResult> Analytics()
        {
            try
            {
                var model = new EduSpark.ViewModels.AnalyticsViewModel
                {
                    UserGrowth = await GetUserGrowthDataAsync(),
                    CourseEnrollments = await GetCourseEnrollmentDataAsync(),
                    QuizPerformance = await GetQuizPerformanceDataAsync(),
                    TopCourses = await GetTopCoursesAsync(),
                    TopInstructors = await GetTopInstructorsAsync()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading analytics");
                TempData["ErrorMessage"] = "Error loading analytics.";
                return View(new EduSpark.ViewModels.AnalyticsViewModel());
            }
        }

        // GET: /Admin/Settings
        public IActionResult Settings()
        {
            return View();
        }

        private async Task<EduSpark.ViewModels.UserStatistics> GetUserStatisticsAsync()
        {
            var users = await _userManager.Users.ToListAsync();
            var roles = await _roleManager.Roles.ToListAsync();

            return new EduSpark.ViewModels.UserStatistics
            {
                TotalStudents = await _userManager.GetUsersInRoleAsync("Student")
                    .ContinueWith(t => t.Result.Count),
                TotalInstructors = await _userManager.GetUsersInRoleAsync("Instructor")
                    .ContinueWith(t => t.Result.Count),
                TotalAdmins = await _userManager.GetUsersInRoleAsync("Admin")
                    .ContinueWith(t => t.Result.Count),
                NewUsersThisMonth = users.Count(u => u.CreatedAt >= DateTime.UtcNow.AddDays(-30))
            };
        }

        private async Task<EduSpark.ViewModels.CourseStatistics> GetCourseStatisticsAsync()
        {
            return new EduSpark.ViewModels.CourseStatistics
            {
                TotalCourses = await _context.Courses.CountAsync(),
                PublishedCourses = await _context.Courses.CountAsync(c => c.IsPublished),
                TotalEnrollments = await _context.Enrollments.CountAsync(),
                AverageEnrollments = await _context.Courses
                    .Select(c => c.Enrollments.Count)
                    .DefaultIfEmpty()
                    .AverageAsync()
            };
        }

        private async Task<List<EduSpark.ViewModels.UserGrowthData>> GetUserGrowthDataAsync()
        {
            var last6Months = Enumerable.Range(0, 6)
                .Select(i => DateTime.UtcNow.AddMonths(-i).ToString("MMM yyyy"))
                .Reverse()
                .ToList();

            var data = new List<EduSpark.ViewModels.UserGrowthData>();

            foreach (var month in last6Months)
            {
                var date = DateTime.ParseExact(month, "MMM yyyy", null);
                var nextMonth = date.AddMonths(1);

                var count = await _userManager.Users
                    .CountAsync(u => u.CreatedAt >= date && u.CreatedAt < nextMonth);

                data.Add(new EduSpark.ViewModels.UserGrowthData { Month = month, UserCount = count });
            }

            return data;
        }

        private async Task<List<EduSpark.ViewModels.CourseEnrollmentData>> GetCourseEnrollmentDataAsync()
        {
            var courses = await _context.Courses
                .Include(c => c.Enrollments)
                .OrderByDescending(c => c.Enrollments.Count)
                .Take(10)
                .ToListAsync();

            return courses.Select(c => new EduSpark.ViewModels.CourseEnrollmentData
            {
                CourseTitle = c.Title,
                EnrollmentCount = c.Enrollments.Count
            }).ToList();
        }

        private async Task<List<EduSpark.ViewModels.QuizPerformanceData>> GetQuizPerformanceDataAsync()
        {
            var quizzes = await _context.Quizzes
                .Include(q => q.QuizAttempts)
                .Where(q => q.QuizAttempts.Any())
                .OrderByDescending(q => q.QuizAttempts.Count)
                .Take(10)
                .ToListAsync();

            return quizzes.Select(q => new EduSpark.ViewModels.QuizPerformanceData
            {
                QuizTitle = q.Title,
                AverageScore = q.QuizAttempts.Average(qa => qa.Score) ?? 0,
                AttemptCount = q.QuizAttempts.Count
            }).ToList();
        }

        private async Task<List<EduSpark.ViewModels.TopCourse>> GetTopCoursesAsync()
        {
            return await _context.Courses
                .Include(c => c.Enrollments)
                .OrderByDescending(c => c.Enrollments.Count)
                .Take(5)
                .Select(c => new EduSpark.ViewModels.TopCourse
                {
                    Title = c.Title,
                    Instructor = c.Instructor.FullName,
                    EnrollmentCount = c.Enrollments.Count,
                    Rating = 4.5 // You would need a rating system for this
                })
                .ToListAsync();
        }

        private async Task<List<EduSpark.ViewModels.TopInstructor>> GetTopInstructorsAsync()
        {
            return await _context.Courses
                .GroupBy(c => c.Instructor)
                .Select(g => new EduSpark.ViewModels.TopInstructor
                {
                    Name = g.Key.FullName,
                    CourseCount = g.Count(),
                    TotalEnrollments = g.Sum(c => c.Enrollments.Count)
                })
                .OrderByDescending(i => i.TotalEnrollments)
                .Take(5)
                .ToListAsync();
        }
    }
}