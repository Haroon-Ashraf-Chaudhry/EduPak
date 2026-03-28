using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;
using EduSpark.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace EduSpark.Controllers
{
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<CoursesController> _logger;

        public CoursesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<CoursesController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: /Courses
        [AllowAnonymous]
        public async Task<IActionResult> Index(string category = null, string search = null, int page = 1)
        {
            try
            {
                var query = _context.Courses
                    .Where(c => c.IsPublished)
                    .Include(c => c.Instructor)
                    .AsQueryable();

                // Apply filters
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

                // Get categories for filter dropdown
                var categories = await _context.Courses
                    .Where(c => c.IsPublished)
                    .Select(c => c.Category)
                    .Distinct()
                    .ToListAsync();

                ViewBag.Categories = categories;
                ViewBag.SelectedCategory = category;
                ViewBag.SearchTerm = search;

                // Pagination
                var pageSize = 9;
                var totalCourses = await query.CountAsync();
                var courses = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = (int)Math.Ceiling(totalCourses / (double)pageSize);
                ViewBag.TotalCourses = totalCourses;

                // Check enrollment status for logged-in users
                if (User.Identity.IsAuthenticated)
                {
                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    var enrolledCourseIds = await _context.Enrollments
                        .Where(e => e.UserId == userId && e.IsActive)
                        .Select(e => e.CourseId)
                        .ToListAsync();
                    ViewBag.EnrolledCourseIds = enrolledCourseIds;
                }

                return View(courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading courses");
                TempData["ErrorMessage"] = "Error loading courses. Please try again.";
                return View(new List<Course>());
            }
        }

        // GET: /Courses/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var course = await _context.Courses
                    .Include(c => c.Instructor)
                    .Include(c => c.Lessons.OrderBy(l => l.Order))
                    .Include(c => c.CourseTags)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (course == null)
                {
                    TempData["ErrorMessage"] = "Course not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Get related courses
                var relatedCourses = await _context.Courses
                    .Where(c => c.Category == course.Category && c.Id != course.Id && c.IsPublished)
                    .Take(3)
                    .ToListAsync();

                ViewBag.RelatedCourses = relatedCourses;

                // Check enrollment for logged-in users
                ViewBag.IsEnrolled = false; // Default to false
                ViewBag.ProgressPercentage = 0;
                ViewBag.CompletedLessonIds = new List<int>();

                if (User.Identity.IsAuthenticated)
                {
                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    var enrollment = await _context.Enrollments
                        .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == id);

                    if (enrollment != null)
                    {
                        ViewBag.IsEnrolled = true;
                        ViewBag.ProgressPercentage = enrollment.ProgressPercentage;

                        // Get completed lessons
                        var completedLessons = await _context.UserLessonProgress
                            .Where(ulp => ulp.UserId == userId && ulp.Lesson.CourseId == id && ulp.IsCompleted)
                            .Select(ulp => ulp.LessonId)
                            .ToListAsync();

                        ViewBag.CompletedLessonIds = completedLessons;
                    }
                }

                return View(course);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course details");
                TempData["ErrorMessage"] = "Error loading course details.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: /Courses/Create
        [Authorize(Roles = "Instructor,Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Courses/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> Create(CourseViewModel courseViewModel)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (string.IsNullOrEmpty(userId))
                    {
                        _logger.LogError("User ID is null or empty when creating course");
                        TempData["ErrorMessage"] = "User authentication error. Please log in again.";
                        return View(courseViewModel);
                    }

                    var course = new Course
                    {
                        Title = courseViewModel.Title,
                        Description = courseViewModel.Description,
                        Category = courseViewModel.Category,
                        ImageUrl = courseViewModel.ImageUrl,
                        Price = courseViewModel.Price,
                        IsPublished = courseViewModel.IsPublished,
                        IsFeatured = courseViewModel.IsFeatured,
                        DifficultyLevel = courseViewModel.DifficultyLevel,
                        DurationDays = courseViewModel.DurationDays,
                        InstructorId = userId,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    _context.Add(course);
                    await _context.SaveChangesAsync();

                    // Handle tags if provided
                    if (courseViewModel.Tags != null && courseViewModel.Tags.Any())
                    {
                        foreach (var tagName in courseViewModel.Tags.Where(t => !string.IsNullOrWhiteSpace(t)))
                        {
                            var tag = new CourseTag 
                            { 
                                TagName = tagName, 
                                CourseId = course.Id 
                            };
                            _context.CourseTags.Add(tag);
                        }
                        await _context.SaveChangesAsync();
                    }

                    _logger.LogInformation("Course {CourseId} created by user {UserId}", course.Id, userId);
                    TempData["SuccessMessage"] = "Course created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                
                // Log validation errors
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogWarning("Model validation failed when creating course: {Errors}", string.Join(", ", errors));
                TempData["ErrorMessage"] = "Please correct the errors and try again.";
                return View(courseViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating course: {Message}", ex.Message);
                if (ex.InnerException != null)
                {
                    _logger.LogError("Inner exception: {InnerMessage}", ex.InnerException.Message);
                    _logger.LogError("Inner exception stack trace: {StackTrace}", ex.InnerException.StackTrace);
                }
                TempData["ErrorMessage"] = $"Error creating course: {ex.Message}";
                if (ex.InnerException != null)
                {
                    TempData["ErrorMessage"] += $" (Details: {ex.InnerException.Message})";
                }
                return View(courseViewModel);
            }
        }

        // GET: /Courses/Edit/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var course = await _context.Courses.FindAsync(id);
                if (course == null)
                {
                    TempData["ErrorMessage"] = "Course not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Check if user is instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to edit this course.";
                    return RedirectToAction(nameof(Index));
                }

                return View(course);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course for edit");
                TempData["ErrorMessage"] = "Error loading course.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Courses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> Edit(int id, Course course)
        {
            if (id != course.Id)
            {
                TempData["ErrorMessage"] = "Course ID mismatch.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                if (ModelState.IsValid)
                {
                    var existingCourse = await _context.Courses.FindAsync(id);
                    if (existingCourse == null)
                    {
                        TempData["ErrorMessage"] = "Course not found.";
                        return RedirectToAction(nameof(Index));
                    }

                    // Check permission
                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (existingCourse.InstructorId != userId && !User.IsInRole("Admin"))
                    {
                        TempData["ErrorMessage"] = "You don't have permission to edit this course.";
                        return RedirectToAction(nameof(Index));
                    }

                    existingCourse.Title = course.Title;
                    existingCourse.Description = course.Description;
                    existingCourse.Category = course.Category;
                    existingCourse.ImageUrl = course.ImageUrl;
                    existingCourse.Price = course.Price;
                    existingCourse.IsPublished = course.IsPublished;
                    existingCourse.IsFeatured = course.IsFeatured;
                    existingCourse.UpdatedAt = DateTime.UtcNow;

                    _context.Update(existingCourse);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Course updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                return View(course);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating course");
                TempData["ErrorMessage"] = "Error updating course.";
                return View(course);
            }
        }

        // POST: /Courses/Enroll/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student,Admin")]
        public async Task<IActionResult> Enroll(int id)
        {
            try
            {
                var course = await _context.Courses.FindAsync(id);
                if (course == null)
                {
                    TempData["ErrorMessage"] = "Course not found.";
                    return RedirectToAction(nameof(Index));
                }

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                
                // Check if already enrolled
                var existingEnrollment = await _context.Enrollments
                    .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == id);

                if (existingEnrollment != null)
                {
                    TempData["WarningMessage"] = "You are already enrolled in this course.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                // Create enrollment
                var enrollment = new Enrollment
                {
                    UserId = userId,
                    CourseId = id,
                    EnrolledAt = DateTime.UtcNow,
                    IsActive = true,
                    AmountPaid = course.Price
                };

                _context.Enrollments.Add(enrollment);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {UserId} enrolled in course {CourseId}", userId, id);
                TempData["SuccessMessage"] = "Successfully enrolled in the course!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enrolling in course");
                TempData["ErrorMessage"] = "Error enrolling in course.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // GET: /Courses/MyCourses
        [Authorize]
        public async Task<IActionResult> MyCourses()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                
                var enrollments = await _context.Enrollments
                    .Where(e => e.UserId == userId && e.IsActive)
                    .Include(e => e.Course)
                    .ThenInclude(c => c.Instructor)
                    .OrderByDescending(e => e.EnrolledAt)
                    .ToListAsync();

                return View(enrollments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user courses");
                TempData["ErrorMessage"] = "Error loading your courses.";
                return View(new List<Enrollment>());
            }
        }

        // GET: /Courses/Manage (for instructors)
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> Manage()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                
                IQueryable<Course> query = _context.Courses
                    .Include(c => c.Enrollments)
                    .Include(c => c.Lessons);

                if (!User.IsInRole("Admin"))
                {
                    query = query.Where(c => c.InstructorId == userId);
                }

                var courses = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
                return View(courses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading manage courses");
                TempData["ErrorMessage"] = "Error loading courses.";
                return View(new List<Course>());
            }
        }

        // GET: /Courses/Lesson/5 (View lesson)
        [Authorize]
        public async Task<IActionResult> Lesson(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogError("User ID is null or empty when loading lesson");
                    TempData["ErrorMessage"] = "User authentication error.";
                    return RedirectToAction(nameof(Index));
                }

                var lesson = await _context.Lessons
                    .Include(l => l.Course)
                    .Include(l => l.Quizzes)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (lesson == null)
                {
                    TempData["ErrorMessage"] = "Lesson not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (lesson.Course == null)
                {
                    _logger.LogError("Course is null for lesson {LessonId}", id);
                    TempData["ErrorMessage"] = "Course information not found for this lesson.";
                    return RedirectToAction(nameof(Index));
                }

                // Check enrollment
                var isEnrolled = await _context.Enrollments
                    .AnyAsync(e => e.UserId == userId && e.CourseId == lesson.CourseId && e.IsActive);

                if (!isEnrolled && !User.IsInRole("Admin") && lesson.Course.InstructorId != userId)
                {
                    TempData["ErrorMessage"] = "You must enroll in the course to access lessons.";
                    return RedirectToAction(nameof(Details), new { id = lesson.CourseId });
                }

                // Get all lessons for navigation
                var courseLessons = await _context.Lessons
                    .Where(l => l.CourseId == lesson.CourseId)
                    .OrderBy(l => l.Order)
                    .ToListAsync();

                ViewBag.CourseLessons = courseLessons;

                // Get completed lessons for navigation
                var completedLessonIds = await _context.UserLessonProgress
                    .Where(ulp => ulp.UserId == userId && ulp.IsCompleted &&
                                  _context.Lessons.Any(l => l.Id == ulp.LessonId && l.CourseId == lesson.CourseId))
                    .Select(ulp => ulp.LessonId)
                    .ToListAsync();

                ViewBag.CompletedLessonIds = completedLessonIds;

                var currentIndex = courseLessons.FindIndex(l => l.Id == id);
                ViewBag.PreviousLesson = currentIndex > 0 ? courseLessons[currentIndex - 1] : null;
                ViewBag.NextLesson = currentIndex < courseLessons.Count - 1 ? courseLessons[currentIndex + 1] : null;
                ViewBag.TotalLessons = courseLessons.Count;
                ViewBag.CurrentLessonIndex = currentIndex + 1;

                // Mark lesson as started - handle errors gracefully
                try
                {
                    var progress = await _context.UserLessonProgress
                        .FirstOrDefaultAsync(ulp => ulp.UserId == userId && ulp.LessonId == id);

                    if (progress == null)
                    {
                        progress = new UserLessonProgress
                        {
                            UserId = userId,
                            LessonId = id,
                            IsStarted = true,
                            StartedAt = DateTime.UtcNow,
                            IsCompleted = false,
                            TimeSpentSeconds = 0,
                            LastPositionSeconds = 0
                        };
                        _context.UserLessonProgress.Add(progress);
                        await _context.SaveChangesAsync();
                    }
                    else if (!progress.IsStarted)
                    {
                        progress.IsStarted = true;
                        progress.StartedAt = DateTime.UtcNow;
                        await _context.SaveChangesAsync();
                    }
                }
                catch (Exception progressEx)
                {
                    // Log but don't fail the entire request if progress tracking fails
                    _logger.LogWarning(progressEx, "Failed to update lesson progress for lesson {LessonId}, user {UserId}", id, userId);
                }

                return View(lesson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading lesson {LessonId}: {Message}", id, ex.Message);
                if (ex.InnerException != null)
                {
                    _logger.LogError("Inner exception: {InnerMessage}", ex.InnerException.Message);
                }
                TempData["ErrorMessage"] = $"Error loading lesson: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Courses/MarkLessonComplete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> MarkLessonComplete(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var progress = await _context.UserLessonProgress
                    .FirstOrDefaultAsync(ulp => ulp.UserId == userId && ulp.LessonId == id);

                if (progress != null && !progress.IsCompleted)
                {
                    progress.IsCompleted = true;
                    progress.CompletedAt = DateTime.UtcNow;
                    
                    // Update course progress
                    var lesson = await _context.Lessons
                        .Include(l => l.Course)
                        .FirstOrDefaultAsync(l => l.Id == id);

                    if (lesson != null)
                    {
                        var completedLessonsCount = await _context.UserLessonProgress
                            .CountAsync(ulp => ulp.UserId == userId && 
                                            ulp.Lesson.CourseId == lesson.CourseId && 
                                            ulp.IsCompleted);

                        var totalLessonsCount = await _context.Lessons
                            .CountAsync(l => l.CourseId == lesson.CourseId);

                        var progressPercentage = (decimal)completedLessonsCount / totalLessonsCount * 100;

                        var enrollment = await _context.Enrollments
                            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == lesson.CourseId);

                        if (enrollment != null)
                        {
                            enrollment.ProgressPercentage = progressPercentage;
                        }
                    }

                    await _context.SaveChangesAsync();

                    return Json(new { success = true, message = "Lesson marked as complete!" });
                }

                return Json(new { success = false, message = "Lesson already completed." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking lesson as complete");
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // GET: /Courses/ManageLessons/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> ManageLessons(int id)
        {
            try
            {
                var course = await _context.Courses
                    .Include(c => c.Lessons.OrderBy(l => l.Order))
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (course == null)
                {
                    TempData["ErrorMessage"] = "Course not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this course.";
                    return RedirectToAction(nameof(Manage));
                }

                return View(course);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course lessons");
                TempData["ErrorMessage"] = "Error loading course lessons.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // GET: /Courses/CreateLesson/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> CreateLesson(int id)
        {
            try
            {
                var course = await _context.Courses.FindAsync(id);
                if (course == null)
                {
                    TempData["ErrorMessage"] = "Course not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this course.";
                    return RedirectToAction(nameof(Manage));
                }

                var maxOrder = await _context.Lessons
                    .Where(l => l.CourseId == id)
                    .Select(l => (int?)l.Order)
                    .MaxAsync() ?? 0;

                var lesson = new Lesson
                {
                    CourseId = id,
                    Order = maxOrder + 1
                };

                return View(lesson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating lesson");
                TempData["ErrorMessage"] = "Error creating lesson.";
                return RedirectToAction(nameof(ManageLessons), new { id });
            }
        }

        // POST: /Courses/CreateLesson
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> CreateLesson([Bind("CourseId,Title,ContentType,ContentUrl,ContentText,ThumbnailUrl,Order,DurationMinutes,IsFreePreview")] Lesson lesson)
        {
            _logger.LogInformation("CreateLesson POST called with CourseId: {CourseId}, Title: {Title}", lesson.CourseId, lesson.Title);

            try
            {
                var course = await _context.Courses.FindAsync(lesson.CourseId);
                if (course == null)
                {
                    _logger.LogWarning("Course not found: {CourseId}", lesson.CourseId);
                    TempData["ErrorMessage"] = "Course not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    _logger.LogWarning("User {UserId} does not have permission to manage course {CourseId}", userId, lesson.CourseId);
                    TempData["ErrorMessage"] = "You don't have permission to manage this course.";
                    return RedirectToAction(nameof(Manage));
                }

                if (ModelState.IsValid)
                {
                    // Check if order is already taken for this course
                    var existingLesson = await _context.Lessons
                        .FirstOrDefaultAsync(l => l.CourseId == lesson.CourseId && l.Order == lesson.Order);

                    if (existingLesson != null)
                    {
                        _logger.LogWarning("Order {Order} already exists for course {CourseId}", lesson.Order, lesson.CourseId);
                        ModelState.AddModelError("Order", $"Order {lesson.Order} is already taken for this course.");
                        TempData["ErrorMessage"] = $"Order {lesson.Order} is already taken for this course.";
                        return View(lesson);
                    }

                    lesson.CreatedAt = DateTime.UtcNow;
                    _context.Add(lesson);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Lesson {LessonId} created for course {CourseId}", lesson.Id, lesson.CourseId);
                    TempData["SuccessMessage"] = "Lesson created successfully!";
                    return RedirectToAction(nameof(ManageLessons), new { id = lesson.CourseId });
                }

                // Log validation errors
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogWarning("Model validation failed: {Errors}", string.Join(", ", errors));
                TempData["ErrorMessage"] = "Please correct the errors and try again.";
                return View(lesson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating lesson for course {CourseId}. Inner exception: {InnerException}", lesson.CourseId, ex.InnerException?.Message ?? "No inner exception");
                TempData["ErrorMessage"] = $"Error creating lesson: {ex.Message}";
                if (ex.InnerException != null)
                {
                    TempData["ErrorMessage"] += $" (Details: {ex.InnerException.Message})";
                }
                return View(lesson);
            }
        }

        // GET: /Courses/EditLesson/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> EditLesson(int id)
        {
            try
            {
                var lesson = await _context.Lessons
                    .Include(l => l.Course)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (lesson == null)
                {
                    TempData["ErrorMessage"] = "Lesson not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this lesson.";
                    return RedirectToAction(nameof(Manage));
                }

                return View(lesson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading lesson for editing");
                TempData["ErrorMessage"] = "Error loading lesson.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // POST: /Courses/EditLesson
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> EditLesson(int id, [Bind("Id,CourseId,Title,ContentType,ContentUrl,ContentText,ThumbnailUrl,Order,DurationMinutes,IsFreePreview")] Lesson lesson)
        {
            if (id != lesson.Id)
            {
                return NotFound();
            }

            try
            {
                var existingLesson = await _context.Lessons
                    .Include(l => l.Course)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (existingLesson == null)
                {
                    TempData["ErrorMessage"] = "Lesson not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (existingLesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this lesson.";
                    return RedirectToAction(nameof(Manage));
                }

                if (ModelState.IsValid)
                {
                    // Check if order is already taken for this course (excluding current lesson)
                    if (existingLesson.Order != lesson.Order)
                    {
                        var orderConflict = await _context.Lessons
                            .FirstOrDefaultAsync(l => l.CourseId == existingLesson.CourseId && l.Order == lesson.Order && l.Id != id);

                        if (orderConflict != null)
                        {
                            _logger.LogWarning("Order {Order} already exists for course {CourseId}", lesson.Order, existingLesson.CourseId);
                            ModelState.AddModelError("Order", $"Order {lesson.Order} is already taken for this course.");
                            TempData["ErrorMessage"] = $"Order {lesson.Order} is already taken for this course.";
                            return View(lesson);
                        }
                    }

                    existingLesson.Title = lesson.Title;
                    existingLesson.ContentType = lesson.ContentType;
                    existingLesson.ContentUrl = lesson.ContentUrl;
                    existingLesson.ContentText = lesson.ContentText;
                    existingLesson.ThumbnailUrl = lesson.ThumbnailUrl;
                    existingLesson.Order = lesson.Order;
                    existingLesson.DurationMinutes = lesson.DurationMinutes;
                    existingLesson.IsFreePreview = lesson.IsFreePreview;

                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Lesson {LessonId} updated", lesson.Id);
                    TempData["SuccessMessage"] = "Lesson updated successfully!";
                    return RedirectToAction(nameof(ManageLessons), new { id = existingLesson.CourseId });
                }

                return View(lesson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating lesson");
                TempData["ErrorMessage"] = "Error updating lesson. Please try again.";
                return View(lesson);
            }
        }

        // POST: /Courses/DeleteLesson/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> DeleteLesson(int id)
        {
            try
            {
                var lesson = await _context.Lessons
                    .Include(l => l.Course)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (lesson == null)
                {
                    TempData["ErrorMessage"] = "Lesson not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to delete this lesson.";
                    return RedirectToAction(nameof(Manage));
                }

                var courseId = lesson.CourseId;
                _context.Lessons.Remove(lesson);
                await _context.SaveChangesAsync();

                // Reorder remaining lessons
                var remainingLessons = await _context.Lessons
                    .Where(l => l.CourseId == courseId)
                    .OrderBy(l => l.Order)
                    .ToListAsync();

                for (int i = 0; i < remainingLessons.Count; i++)
                {
                    remainingLessons[i].Order = i + 1;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Lesson {LessonId} deleted", id);
                TempData["SuccessMessage"] = "Lesson deleted successfully!";
                return RedirectToAction(nameof(ManageLessons), new { id = courseId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting lesson");
                TempData["ErrorMessage"] = "Error deleting lesson. Please try again.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // POST: /Courses/ReorderLessons
        [HttpPost]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> ReorderLessons(int courseId, List<int> lessonIds)
        {
            try
            {
                var course = await _context.Courses.FindAsync(courseId);
                if (course == null)
                {
                    return Json(new { success = false, message = "Course not found." });
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    return Json(new { success = false, message = "You don't have permission to manage this course." });
                }

                for (int i = 0; i < lessonIds.Count; i++)
                {
                    var lesson = await _context.Lessons.FindAsync(lessonIds[i]);
                    if (lesson != null && lesson.CourseId == courseId)
                    {
                        lesson.Order = i + 1;
                    }
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Lessons reordered for course {CourseId}", courseId);
                return Json(new { success = true, message = "Lessons reordered successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reordering lessons");
                return Json(new { success = false, message = "Error reordering lessons." });
            }
        }

        // GET: /Courses/ManageQuizzes/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> ManageQuizzes(int id)
        {
            try
            {
                // Check if user is the instructor or admin first
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogError("User ID is null or empty");
                    TempData["ErrorMessage"] = "User authentication error.";
                    return RedirectToAction(nameof(Manage));
                }

                // Load lesson with Course
                var lesson = await _context.Lessons
                    .Include(l => l.Course)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (lesson == null)
                {
                    TempData["ErrorMessage"] = "Lesson not found.";
                    return RedirectToAction(nameof(Manage));
                }

                if (lesson.Course == null)
                {
                    _logger.LogError("Course is null for lesson {LessonId}", id);
                    TempData["ErrorMessage"] = "Course information not found for this lesson.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check permissions
                if (lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this lesson.";
                    return RedirectToAction(nameof(Manage));
                }

                // Load Quizzes with Questions in a separate query
                var quizzes = await _context.Quizzes
                    .Where(q => q.LessonId == id)
                    .Include(q => q.Questions)
                    .ToListAsync();

                // Assign quizzes to lesson
                lesson.Quizzes = quizzes;

                return View(lesson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading lesson quizzes for lesson {LessonId}: {Message}", id, ex.Message);
                if (ex.InnerException != null)
                {
                    _logger.LogError("Inner exception: {InnerMessage}", ex.InnerException.Message);
                    _logger.LogError("Inner exception stack trace: {StackTrace}", ex.InnerException.StackTrace);
                }
                TempData["ErrorMessage"] = $"Error loading lesson quizzes: {ex.Message}";
                return RedirectToAction(nameof(Manage));
            }
        }

        // GET: /Courses/CreateQuiz/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> CreateQuiz(int id)
        {
            try
            {
                var lesson = await _context.Lessons
                    .Include(l => l.Course)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (lesson == null)
                {
                    TempData["ErrorMessage"] = "Lesson not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this lesson.";
                    return RedirectToAction(nameof(Manage));
                }

                var quiz = new Quiz
                {
                    LessonId = id,
                    PassingScore = 70,
                    MaxAttempts = 3,
                    TimeLimitSeconds = 600, // 10 minutes
                    ShowResultsImmediately = true,
                    AllowRetake = true
                };

                ViewBag.CourseId = lesson.CourseId;

                return View(quiz);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create quiz form");
                TempData["ErrorMessage"] = "Error loading create quiz form.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // POST: /Courses/CreateQuiz
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> CreateQuiz(Quiz quiz)
        {
            try
            {
                var lesson = await _context.Lessons
                    .Include(l => l.Course)
                    .FirstOrDefaultAsync(l => l.Id == quiz.LessonId);

                if (lesson == null)
                {
                    TempData["ErrorMessage"] = "Lesson not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this lesson.";
                    return RedirectToAction(nameof(Manage));
                }

                if (ModelState.IsValid)
                {
                    // Create a new Quiz object to avoid identity column issues
                    var newQuiz = new Quiz
                    {
                        LessonId = quiz.LessonId,
                        Title = quiz.Title,
                        Description = quiz.Description,
                        TimeLimitSeconds = quiz.TimeLimitSeconds,
                        PassingScore = quiz.PassingScore,
                        MaxAttempts = quiz.MaxAttempts,
                        RandomizeQuestions = quiz.RandomizeQuestions,
                        ShowResultsImmediately = quiz.ShowResultsImmediately,
                        AllowRetake = quiz.AllowRetake,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Add(newQuiz);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Quiz {QuizId} created for lesson {LessonId}", newQuiz.Id, newQuiz.LessonId);
                    TempData["SuccessMessage"] = "Quiz created successfully!";
                    return RedirectToAction(nameof(ManageQuizzes), new { id = newQuiz.LessonId });
                }

                return View(quiz);
            }
            catch (Exception ex)
            {
                // Log the detailed error with inner exceptions
                _logger.LogError(ex, "Error creating quiz for lesson {LessonId}: {Message}", quiz?.LessonId ?? 0, ex.Message);

                // Get inner exception details if available
                var innerException = ex.InnerException;
                while (innerException != null)
                {
                    _logger.LogError("Inner exception: {Message}", innerException.Message);
                    innerException = innerException.InnerException;
                }

                TempData["ErrorMessage"] = $"Error creating quiz: {ex.Message}";
                if (ex.InnerException != null)
                {
                    TempData["ErrorMessage"] += $" (Inner: {ex.InnerException.Message})";
                }
                return View(quiz);
            }
        }

        // GET: /Courses/EditQuiz/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> EditQuiz(int id)
        {
            try
            {
                var quiz = await _context.Quizzes
                    .Include(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (quiz == null)
                {
                    TempData["ErrorMessage"] = "Quiz not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (quiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this quiz.";
                    return RedirectToAction(nameof(Manage));
                }

                ViewBag.CourseId = quiz.Lesson.CourseId;

                return View(quiz);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quiz for editing");
                TempData["ErrorMessage"] = "Error loading quiz.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // POST: /Courses/EditQuiz
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> EditQuiz(int id, Quiz quiz)
        {
            if (id != quiz.Id)
            {
                return NotFound();
            }

            try
            {
                var existingQuiz = await _context.Quizzes
                    .Include(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (existingQuiz == null)
                {
                    TempData["ErrorMessage"] = "Quiz not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (existingQuiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this quiz.";
                    return RedirectToAction(nameof(Manage));
                }

                if (ModelState.IsValid)
                {
                    existingQuiz.Title = quiz.Title;
                    existingQuiz.Description = quiz.Description;
                    existingQuiz.TimeLimitSeconds = quiz.TimeLimitSeconds;
                    existingQuiz.PassingScore = quiz.PassingScore;
                    existingQuiz.MaxAttempts = quiz.MaxAttempts;
                    existingQuiz.RandomizeQuestions = quiz.RandomizeQuestions;
                    existingQuiz.ShowResultsImmediately = quiz.ShowResultsImmediately;
                    existingQuiz.AllowRetake = quiz.AllowRetake;

                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Quiz {QuizId} updated", quiz.Id);
                    TempData["SuccessMessage"] = "Quiz updated successfully!";
                    return RedirectToAction(nameof(ManageQuizzes), new { id = existingQuiz.LessonId });
                }

                return View(quiz);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating quiz");
                TempData["ErrorMessage"] = "Error updating quiz. Please try again.";
                return View(quiz);
            }
        }

        // POST: /Courses/DeleteQuiz/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> DeleteQuiz(int id)
        {
            try
            {
                var quiz = await _context.Quizzes
                    .Include(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (quiz == null)
                {
                    TempData["ErrorMessage"] = "Quiz not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (quiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this quiz.";
                    return RedirectToAction(nameof(Manage));
                }

                _context.Quizzes.Remove(quiz);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Quiz {QuizId} deleted", id);
                TempData["SuccessMessage"] = "Quiz deleted successfully!";
                return RedirectToAction(nameof(ManageQuizzes), new { id = quiz.LessonId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting quiz");
                TempData["ErrorMessage"] = "Error deleting quiz. Please try again.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // GET: /Courses/ManageQuestions/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> ManageQuestions(int id)
        {
            try
            {
                var quiz = await _context.Quizzes
                    .Include(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .Include(q => q.Questions.OrderBy(qn => qn.Order))
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (quiz == null)
                {
                    TempData["ErrorMessage"] = "Quiz not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (quiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this quiz.";
                    return RedirectToAction(nameof(Manage));
                }

                ViewBag.CourseId = quiz.Lesson.CourseId;

                return View(quiz);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quiz questions");
                TempData["ErrorMessage"] = "Error loading quiz questions.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // GET: /Courses/CreateQuestion/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> CreateQuestion(int id)
        {
            try
            {
                var quiz = await _context.Quizzes
                    .Include(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (quiz == null)
                {
                    TempData["ErrorMessage"] = "Quiz not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (quiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this quiz.";
                    return RedirectToAction(nameof(Manage));
                }

                var question = new Question
                {
                    QuizId = id,
                    QuestionType = "MCQ",
                    Marks = 1.0M,
                    IsActive = true
                };

                ViewBag.CourseId = quiz.Lesson.CourseId;
                ViewBag.LessonId = quiz.LessonId;

                return View(question);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create question form");
                TempData["ErrorMessage"] = "Error loading create question form.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // POST: /Courses/CreateQuestion
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> CreateQuestion(Question question, int? correctChoiceIndex)
        {
            try
            {
                var quiz = await _context.Quizzes
                    .Include(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .FirstOrDefaultAsync(q => q.Id == question.QuizId);

                if (quiz == null)
                {
                    TempData["ErrorMessage"] = "Quiz not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (quiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this quiz.";
                    return RedirectToAction(nameof(Manage));
                }

                if (ModelState.IsValid)
                {
                    // Set question order
                    var maxOrder = await _context.Questions
                        .Where(q => q.QuizId == question.QuizId)
                        .Select(q => (int?)q.Order)
                        .MaxAsync() ?? 0;

                    // Create a new Question object to avoid identity column issues
                    var newQuestion = new Question
                    {
                        QuizId = question.QuizId,
                        QuestionText = question.QuestionText,
                        QuestionType = question.QuestionType,
                        Explanation = question.Explanation,
                        Marks = question.Marks,
                        Order = maxOrder + 1,
                        IsActive = question.IsActive
                    };

                    _context.Add(newQuestion);
                    await _context.SaveChangesAsync();

                    // Handle choices from form data
                    var choiceTexts = Request.Form["choices[].ChoiceText"].ToArray();
                    var choiceOrders = Request.Form["choices[].Order"].ToArray();

                    if (choiceTexts.Any() && choiceTexts.Length > 0)
                    {
                        for (int i = 0; i < choiceTexts.Length; i++)
                        {
                            var choiceText = choiceTexts[i];
                            if (!string.IsNullOrWhiteSpace(choiceText))
                            {
                                var choice = new Choice
                                {
                                    QuestionId = newQuestion.Id,
                                    ChoiceText = choiceText,
                                    IsCorrect = (correctChoiceIndex.HasValue && i == correctChoiceIndex.Value),
                                    Order = i + 1
                                };
                                _context.Add(choice);
                            }
                        }
                        await _context.SaveChangesAsync();
                    }

                    _logger.LogInformation("Question {QuestionId} created for quiz {QuizId}", question.Id, question.QuizId);
                    TempData["SuccessMessage"] = "Question created successfully!";
                    return RedirectToAction(nameof(ManageQuestions), new { id = question.QuizId });
                }

                ViewBag.CourseId = quiz.Lesson.CourseId;
                ViewBag.LessonId = quiz.LessonId;
                return View(question);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating question for quiz {QuizId}", question.QuizId);
                var innerMessage = ex.InnerException?.Message ?? "No inner exception";
                TempData["ErrorMessage"] = $"Error creating question: {ex.Message}. Inner: {innerMessage}";
                return View(question);
            }
        }

        // GET: /Courses/EditQuestion/5
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> EditQuestion(int id)
        {
            try
            {
                var question = await _context.Questions
                    .Include(q => q.Quiz)
                    .ThenInclude(qz => qz.Lesson)
                    .ThenInclude(l => l.Course)
                    .Include(q => q.Choices.OrderBy(c => c.Order))
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (question == null)
                {
                    TempData["ErrorMessage"] = "Question not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (question.Quiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this question.";
                    return RedirectToAction(nameof(Manage));
                }

                ViewBag.CourseId = question.Quiz.Lesson.CourseId;
                ViewBag.LessonId = question.Quiz.LessonId;

                return View(question);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading question for editing");
                TempData["ErrorMessage"] = "Error loading question.";
                return RedirectToAction(nameof(Manage));
            }
        }

        // POST: /Courses/EditQuestion
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> EditQuestion(int id, Question question, List<Choice> choices, int? correctChoiceIndex)
        {
            if (id != question.Id)
            {
                return NotFound();
            }

            try
            {
                var existingQuestion = await _context.Questions
                    .Include(q => q.Quiz)
                    .ThenInclude(qz => qz.Lesson)
                    .ThenInclude(l => l.Course)
                    .Include(q => q.Choices)
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (existingQuestion == null)
                {
                    TempData["ErrorMessage"] = "Question not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (existingQuestion.Quiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this question.";
                    return RedirectToAction(nameof(Manage));
                }

                if (ModelState.IsValid)
                {
                    existingQuestion.QuestionText = question.QuestionText;
                    existingQuestion.QuestionType = question.QuestionType;
                    existingQuestion.Explanation = question.Explanation;
                    existingQuestion.Marks = question.Marks;
                    existingQuestion.IsActive = question.IsActive;

                    // Update choices
                    if (choices != null)
                    {
                        // Get existing choice IDs
                        var existingChoiceIds = choices.Where(c => c.Id > 0).Select(c => c.Id).ToList();

                        // Remove existing choices not in the new list
                        var choicesToRemove = existingQuestion.Choices
                            .Where(c => !existingChoiceIds.Contains(c.Id))
                            .ToList();

                        foreach (var choice in choicesToRemove)
                        {
                            _context.Choices.Remove(choice);
                        }

                        // Update or add choices
                        foreach (var choice in choices)
                        {
                            if (!string.IsNullOrWhiteSpace(choice.ChoiceText))
                            {
                                if (choice.Id > 0)
                                {
                                    // Update existing choice
                                    var existingChoice = existingQuestion.Choices.FirstOrDefault(c => c.Id == choice.Id);
                                    if (existingChoice != null)
                                    {
                                        existingChoice.ChoiceText = choice.ChoiceText;
                                        existingChoice.IsCorrect = choices.IndexOf(choice) == correctChoiceIndex;
                                        existingChoice.Order = choices.IndexOf(choice) + 1;
                                    }
                                }
                                else
                                {
                                    // Add new choice
                                    choice.QuestionId = question.Id;
                                    choice.IsCorrect = choices.IndexOf(choice) == correctChoiceIndex;
                                    choice.Order = choices.IndexOf(choice) + 1;
                                    _context.Add(choice);
                                }
                            }
                        }
                    }

                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Question {QuestionId} updated", question.Id);
                    TempData["SuccessMessage"] = "Question updated successfully!";
                    return RedirectToAction(nameof(ManageQuestions), new { id = existingQuestion.QuizId });
                }

                return View(question);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating question");
                TempData["ErrorMessage"] = "Error updating question. Please try again.";
                return View(question);
            }
        }

        // POST: /Courses/DeleteQuestion/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> DeleteQuestion(int id)
        {
            try
            {
                var question = await _context.Questions
                    .Include(q => q.Quiz)
                    .ThenInclude(qz => qz.Lesson)
                    .ThenInclude(l => l.Course)
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (question == null)
                {
                    TempData["ErrorMessage"] = "Question not found.";
                    return RedirectToAction(nameof(Manage));
                }

                // Check if user is the instructor or admin
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (question.Quiz.Lesson.Course.InstructorId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to manage this question.";
                    return RedirectToAction(nameof(Manage));
                }

                _context.Questions.Remove(question);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Question {QuestionId} deleted", id);
                TempData["SuccessMessage"] = "Question deleted successfully!";
                return RedirectToAction(nameof(ManageQuestions), new { id = question.QuizId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting question");
                TempData["ErrorMessage"] = "Error deleting question. Please try again.";
                return RedirectToAction(nameof(Manage));
            }
        }
    }
}