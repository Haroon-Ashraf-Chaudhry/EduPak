using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using EduSpark.Models;
using EduSpark.ViewModels;
using EduSpark.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EduSpark.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<AccountController> _logger;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<AccountController> logger,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _context = context;
        }

        // GET: /Account/Register
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(EduSpark.ViewModels.RegisterViewModel model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var user = new ApplicationUser
                    {
                        UserName = model.Email,
                        Email = model.Email,
                        FullName = model.FullName,
                        Role = model.Role,
                        CreatedAt = DateTime.UtcNow
                    };

                    var result = await _userManager.CreateAsync(user, model.Password);

                    if (result.Succeeded)
                    {
                        // Assign role
                        await _userManager.AddToRoleAsync(user, model.Role);

                        // Sign in the user
                        await _signInManager.SignInAsync(user, isPersistent: false);

                        _logger.LogInformation("User {Email} registered as {Role}", model.Email, model.Role);
                        TempData["SuccessMessage"] = "Registration successful! Welcome to EduSpark.";

                        return RedirectToAction("Index", "Home");
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                ModelState.AddModelError(string.Empty, "An error occurred during registration.");
                return View(model);
            }
        }

        // GET: /Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(EduSpark.ViewModels.LoginViewModel model, string returnUrl = null)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var result = await _signInManager.PasswordSignInAsync(
                        model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

                    if (result.Succeeded)
                    {
                        // Update last login time
                        var user = await _userManager.FindByEmailAsync(model.Email);
                        if (user != null)
                        {
                            user.LastLoginAt = DateTime.UtcNow;
                            await _userManager.UpdateAsync(user);
                        }

                        _logger.LogInformation("User {Email} logged in", model.Email);
                        return RedirectToLocal(returnUrl);
                    }

                    if (result.IsLockedOut)
                    {
                        _logger.LogWarning("User account {Email} locked out", model.Email);
                        return RedirectToAction(nameof(Lockout));
                    }

                    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                ModelState.AddModelError(string.Empty, "An error occurred during login.");
                return View(model);
            }
        }

        // GET: /Account/Lockout
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Lockout()
        {
            return View();
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out");
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Profile
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return NotFound();
                }

                var model = new EduSpark.ViewModels.ProfileViewModel
                {
                    Email = user.Email,
                    FullName = user.FullName,
                    Role = user.Role,
                    Bio = user.Bio,
                    AvatarUrl = user.AvatarUrl
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading profile");
                TempData["ErrorMessage"] = "Error loading profile.";
                return RedirectToAction("Index", "Home");
            }
        }

        // POST: /Account/Profile
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(EduSpark.ViewModels.ProfileViewModel model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    var user = await _userManager.FindByIdAsync(userId);

                    if (user == null)
                    {
                        return NotFound();
                    }

                    user.FullName = model.FullName;
                    user.Bio = model.Bio;
                    user.AvatarUrl = model.AvatarUrl;

                    var result = await _userManager.UpdateAsync(user);

                    if (result.Succeeded)
                    {
                        TempData["SuccessMessage"] = "Profile updated successfully!";
                        return RedirectToAction(nameof(Profile));
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile");
                ModelState.AddModelError(string.Empty, "An error occurred while updating profile.");
                return View(model);
            }
        }

        // GET: /Account/ChangePassword
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: /Account/ChangePassword
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(EduSpark.ViewModels.ChangePasswordViewModel model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    var user = await _userManager.FindByIdAsync(userId);

                    if (user == null)
                    {
                        return NotFound();
                    }

                    var result = await _userManager.ChangePasswordAsync(
                        user, model.CurrentPassword, model.NewPassword);

                    if (result.Succeeded)
                    {
                        await _signInManager.RefreshSignInAsync(user);
                        TempData["SuccessMessage"] = "Password changed successfully!";
                        return RedirectToAction(nameof(Profile));
                    }

                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                ModelState.AddModelError(string.Empty, "An error occurred while changing password.");
                return View(model);
            }
        }

        // GET: /Account/Dashboard
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var user = await _userManager.FindByIdAsync(userId);

                var model = new EduSpark.ViewModels.DashboardViewModel
                {
                    User = new EduSpark.ViewModels.UserProfileViewModel
                    {
                        Id = user.Id,
                        Email = user.Email,
                        FullName = user.FullName,
                        Role = user.Role,
                        Bio = user.Bio,
                        AvatarUrl = user.AvatarUrl,
                        CreatedAt = user.CreatedAt
                    },
                    EnrolledCoursesCount = await _context.Enrollments
                        .CountAsync(e => e.UserId == userId && e.IsActive),
                    CompletedCoursesCount = await _context.Enrollments
                        .CountAsync(e => e.UserId == userId && e.CompletedAt != null),
                    QuizAttemptsCount = await _context.QuizAttempts
                        .CountAsync(qa => qa.UserId == userId),
                    RecentEnrollments = await _context.Enrollments
                        .Where(e => e.UserId == userId && e.IsActive)
                        .Include(e => e.Course)
                        .OrderByDescending(e => e.EnrolledAt)
                        .Take(5)
                        .ToListAsync(),
                    RecentQuizAttempts = await _context.QuizAttempts
                        .Where(qa => qa.UserId == userId)
                        .Include(qa => qa.Quiz)
                        .ThenInclude(q => q.Lesson)
                        .ThenInclude(l => l.Course)
                        .OrderByDescending(qa => qa.StartedAt)
                        .Take(5)
                        .Select(qa => new EduSpark.ViewModels.UserQuizAttemptViewModel
                        {
                            Id = qa.Id,
                            QuizTitle = qa.Quiz.Title,
                            Score = qa.Score,
                            IsPassed = qa.IsPassed,
                            StartedAt = qa.StartedAt,
                            FinishedAt = qa.FinishedAt,
                            TimeTakenSeconds = qa.TimeTakenSeconds,
                            Quiz = qa.Quiz
                        })
                        .ToListAsync()
                };

                if (user.Role == "Instructor" || user.Role == "Admin")
                {
                    model.CreatedCoursesCount = await _context.Courses
                        .CountAsync(c => c.InstructorId == userId);
                    model.TotalEnrollments = await _context.Enrollments
                        .CountAsync(e => e.Course.InstructorId == userId);
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard");
                TempData["ErrorMessage"] = "Error loading dashboard.";
                return RedirectToAction("Index", "Home");
            }
        }

        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }
    }


}