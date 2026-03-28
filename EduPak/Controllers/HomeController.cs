using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.Diagnostics;

namespace EduSpark.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var featuredCourses = await _context.Courses
                    .Where(c => c.IsPublished && c.IsFeatured)
                    .Include(c => c.Instructor)
                    .Take(6)
                    .ToListAsync();

                var categories = await _context.Courses
                    .Where(c => c.IsPublished)
                    .Select(c => c.Category)
                    .Distinct()
                    .Take(5)
                    .ToListAsync();

                ViewBag.Categories = categories;
                return View(featuredCourses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading home page");
                return View(new List<Course>());
            }
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Content("");
                }

                var notifications = await _context.Notifications
                    .Where(n => n.UserId == user.Id && !n.IsRead)
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(5)
                    .ToListAsync();

                if (!notifications.Any())
                {
                    return Content("");
                }

                var unreadCount = notifications.Count;

                var html = $@"
                    <div class='alert alert-info alert-dismissible fade show' role='alert'>
                        <div class='d-flex align-items-center'>
                            <i class='bi bi-bell-fill me-2'></i>
                            <div>
                                <strong>You have {unreadCount} new notification{(unreadCount > 1 ? "s" : "")}</strong>
                                <div class='mt-2'>";

                foreach (var notification in notifications.Take(2))
                {
                    html += $@"
                                    <div class='notification-item mb-1'>
                                        <small class='text-muted'>
                                            <strong>{notification.Title}:</strong> {notification.Message}
                                            {(string.IsNullOrEmpty(notification.ActionUrl) ? "" : $"<a href='{notification.ActionUrl}' class='ms-2 text-decoration-none'>View</a>")}
                                        </small>
                                    </div>";
                }

                if (unreadCount > 2)
                {
                    html += $"<small class='text-muted'>...and {unreadCount - 2} more</small>";
                }

                html += @"
                                </div>
                            </div>
                        </div>
                        <button type='button' class='btn-close' data-bs-dismiss='alert' aria-label='Close'></button>
                    </div>";

                return Content(html);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting notifications");
                return Content("");
            }
        }

        [HttpPost]
        public async Task<IActionResult> MarkNotificationAsRead(int id)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Json(new { success = false });
                }

                var notification = await _context.Notifications
                    .FirstOrDefaultAsync(n => n.Id == id && n.UserId == user.Id);

                if (notification != null)
                {
                    notification.IsRead = true;
                    await _context.SaveChangesAsync();
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking notification as read");
                return Json(new { success = false });
            }
        }
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public class ErrorViewModel
        {
            public string? RequestId { get; set; }
            public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
        }
    }
}