using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;
using EduSpark.ViewModels;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace EduSpark.Controllers
{
    [Authorize]
    public class QuizController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<QuizController> _logger;

        public QuizController(ApplicationDbContext context, ILogger<QuizController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /Quiz/Take/5 (Start quiz)
        [HttpGet]
        public async Task<IActionResult> Take(int id)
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
                    return RedirectToAction("Index", "Courses");
                }

                // Check enrollment
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var isEnrolled = await _context.Enrollments
                    .AnyAsync(e => e.UserId == userId && e.CourseId == quiz.Lesson.CourseId && e.IsActive);

                if (!isEnrolled && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You must enroll in the course to take quizzes.";
                    return RedirectToAction("Details", "Courses", new { id = quiz.Lesson.CourseId });
                }

                // Check attempts
                var attemptCount = await _context.QuizAttempts
                    .CountAsync(qa => qa.UserId == userId && qa.QuizId == id);

                if (attemptCount >= quiz.MaxAttempts)
                {
                    TempData["ErrorMessage"] = $"Maximum attempts ({quiz.MaxAttempts}) reached for this quiz.";
                    return RedirectToAction("Lesson", "Courses", new { id = quiz.LessonId });
                }

                // Get questions
                var questions = await _context.Questions
                    .Where(q => q.QuizId == id && q.IsActive)
                    .Include(q => q.Choices)
                    .ToListAsync();

                if (quiz.RandomizeQuestions)
                {
                    questions = questions.OrderBy(x => Guid.NewGuid()).ToList();
                }

                ViewBag.Quiz = quiz;
                ViewBag.AttemptNumber = attemptCount + 1;
                ViewBag.TimeLimit = quiz.TimeLimitSeconds;

                return View(questions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quiz");
                TempData["ErrorMessage"] = "Error loading quiz.";
                return RedirectToAction("Index", "Courses");
            }
        }

        // POST: /Quiz/Submit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int id, [FromBody] QuizSubmissionModel submission)
        {
            try
            {
                if (submission == null || submission.Answers == null)
                {
                    return Json(new { success = false, message = "Invalid submission data." });
                }

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "User not authenticated." });
                }
                var quiz = await _context.Quizzes
                    .Include(q => q.Lesson)
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (quiz == null)
                {
                    return Json(new { success = false, message = "Quiz not found." });
                }

                // Create quiz attempt
                var attempt = new QuizAttempt
                {
                    UserId = userId,
                    QuizId = id,
                    StartedAt = DateTime.UtcNow,
                    AttemptNumber = await _context.QuizAttempts
                        .CountAsync(qa => qa.UserId == userId && qa.QuizId == id) + 1
                };

                _context.QuizAttempts.Add(attempt);
                await _context.SaveChangesAsync();

                // Process answers and calculate score
                int correctAnswers = 0;
                int totalQuestions = 0;
                decimal totalMarks = 0;
                decimal obtainedMarks = 0;

                foreach (var answer in submission.Answers)
                {
                    var question = await _context.Questions
                        .Include(q => q.Choices)
                        .FirstOrDefaultAsync(q => q.Id == answer.QuestionId);

                    if (question == null) continue;

                    totalQuestions++;
                    totalMarks += question.Marks;

                    var isCorrect = false;
                    decimal marksObtained = 0;

                    if (question.QuestionType == "MCQ" || question.QuestionType == "TrueFalse")
                    {
                        var selectedChoice = question.Choices?.FirstOrDefault(c => c.Id == answer.SelectedChoiceId);
                        isCorrect = selectedChoice?.IsCorrect ?? false;
                    }
                    else if (question.QuestionType == "ShortAnswer")
                    {
                        // For short answer questions, use the CorrectAnswer field
                        if (!string.IsNullOrEmpty(question.CorrectAnswer))
                        {
                            isCorrect = string.Equals(answer.AnswerText?.Trim(), question.CorrectAnswer.Trim(), 
                                StringComparison.OrdinalIgnoreCase);
                        }
                        else
                        {
                            // No correct answer stored - treat as incorrect
                            isCorrect = false;
                        }
                    }

                    if (isCorrect)
                    {
                        correctAnswers++;
                        marksObtained = question.Marks;
                    }

                    // Save answer
                    var answerRecord = new Answer
                    {
                        AttemptId = attempt.Id,
                        QuestionId = question.Id,
                        SelectedChoiceId = answer.SelectedChoiceId,
                        AnswerText = answer.AnswerText,
                        IsCorrect = isCorrect,
                        MarksObtained = marksObtained,
                        AnsweredAt = DateTime.UtcNow
                    };

                    _context.Answers.Add(answerRecord);
                    obtainedMarks += marksObtained;
                }

                // Calculate score
                var scorePercentage = totalMarks > 0 ? (obtainedMarks / totalMarks) * 100 : 0;
                attempt.Score = scorePercentage;
                attempt.FinishedAt = DateTime.UtcNow;
                attempt.IsPassed = scorePercentage >= quiz.PassingScore;
                attempt.TimeTakenSeconds = (int)(DateTime.UtcNow - attempt.StartedAt).TotalSeconds;

                // Check time limit
                if (quiz.TimeLimitSeconds > 0 && attempt.TimeTakenSeconds > quiz.TimeLimitSeconds)
                {
                    attempt.IsTimeExceeded = true;
                    attempt.IsPassed = false;
                }

                await _context.SaveChangesAsync();

                // Check for certificate eligibility
                if (attempt.IsPassed)
                {
                    await CheckCertificateEligibility(userId, quiz.Lesson.CourseId);
                }

                // Return results
                var results = new EduSpark.ViewModels.QuizResultViewModel
                {
                    AttemptId = attempt.Id,
                    QuizId = quiz.Id,
                    QuizTitle = quiz.Title,
                    Score = scorePercentage,
                    IsPassed = attempt.IsPassed,
                    CorrectAnswers = correctAnswers,
                    TotalQuestions = totalQuestions,
                    TimeTakenSeconds = attempt.TimeTakenSeconds,
                    TimeLimitSeconds = quiz.TimeLimitSeconds,
                    IsTimeExceeded = attempt.IsTimeExceeded,
                    AttemptNumber = attempt.AttemptNumber,
                    StartedAt = attempt.StartedAt,
                    FinishedAt = attempt.FinishedAt,
                    PerformanceMessage = attempt.IsPassed ? "Congratulations! You passed the quiz." : "You didn't pass this time. Keep practicing!"
                };

                return Json(new { success = true, results, passingScore = quiz.PassingScore });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting quiz");
                return Json(new { success = false, message = "Error submitting quiz: " + ex.Message });
            }
        }

        // GET: /Quiz/Results/5 (View quiz results)
        public async Task<IActionResult> Results(int id)
        {
            try
            {
                var attempt = await _context.QuizAttempts
                    .Include(qa => qa.Quiz)
                    .ThenInclude(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .Include(qa => qa.Answers)
                    .ThenInclude(a => a.Question)
                    .ThenInclude(q => q.Choices)
                    .FirstOrDefaultAsync(qa => qa.Id == id);

                if (attempt == null)
                {
                    TempData["ErrorMessage"] = "Quiz attempt not found.";
                    return RedirectToAction("Index", "Courses");
                }

                // Check permission
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (attempt.UserId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to view these results.";
                    return RedirectToAction("Index", "Courses");
                }

                return View(attempt);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quiz results");
                TempData["ErrorMessage"] = "Error loading quiz results.";
                return RedirectToAction("Index", "Courses");
            }
        }

        // GET: /Quiz/History (User's quiz history)
        public async Task<IActionResult> History()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                
                var attempts = await _context.QuizAttempts
                    .Where(qa => qa.UserId == userId)
                    .Include(qa => qa.Quiz)
                    .ThenInclude(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .OrderByDescending(qa => qa.StartedAt)
                    .ToListAsync();

                return View(attempts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quiz history");
                TempData["ErrorMessage"] = "Error loading quiz history.";
                return View(new List<QuizAttempt>());
            }
        }

        // GET: /Quiz/Leaderboard/5
        [AllowAnonymous]
        public async Task<IActionResult> Leaderboard(int id)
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
                    return RedirectToAction("Index", "Courses");
                }

                var leaderboard = await _context.QuizAttempts
                    .Where(qa => qa.QuizId == id && qa.FinishedAt != null)
                    .Include(qa => qa.User)
                    .GroupBy(qa => qa.UserId)
                    .Select(g => new LeaderboardEntry
                    {
                        UserId = g.Key,
                        UserName = g.First().User.FullName,
                        BestScore = g.Max(qa => qa.Score) ?? 0,
                        Attempts = g.Count(),
                        LastAttempt = g.Max(qa => qa.FinishedAt)
                    })
                    .OrderByDescending(entry => entry.BestScore)
                    .Take(20)
                    .ToListAsync();

                ViewBag.Quiz = quiz;
                return View(leaderboard);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading leaderboard");
                TempData["ErrorMessage"] = "Error loading leaderboard.";
                return View(new List<LeaderboardEntry>());
            }
        }

        private async Task CheckCertificateEligibility(string userId, int courseId)
        {
            try
            {
                var courseQuizzes = await _context.Quizzes
                    .Where(q => q.Lesson.CourseId == courseId)
                    .ToListAsync();

                var userPassedQuizzes = await _context.QuizAttempts
                    .Where(qa => qa.UserId == userId && 
                                qa.Quiz.Lesson.CourseId == courseId && 
                                qa.IsPassed && 
                                qa.FinishedAt != null)
                    .Select(qa => qa.QuizId)
                    .Distinct()
                    .CountAsync();

                // If user passed all quizzes, generate certificate
                if (userPassedQuizzes >= courseQuizzes.Count)
                {
                    var existingCertificate = await _context.Certificates
                        .FirstOrDefaultAsync(c => c.UserId == userId && c.CourseId == courseId);

                    if (existingCertificate == null)
                    {
                        var certificate = new Certificate
                        {
                            UserId = userId,
                            CourseId = courseId,
                            CertificateNumber = $"EDU-{Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper()}",
                            IssuedAt = DateTime.UtcNow
                        };

                        _context.Certificates.Add(certificate);
                        await _context.SaveChangesAsync();

                        _logger.LogInformation("Certificate generated for user {UserId} in course {CourseId}", 
                            userId, courseId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking certificate eligibility");
            }
        }
    }

    // View Models
    public class QuizSubmissionModel
    {
        public List<AnswerSubmission> Answers { get; set; }
    }

    public class AnswerSubmission
    {
        public int QuestionId { get; set; }
        public int? SelectedChoiceId { get; set; }
        public string AnswerText { get; set; }
    }

    public class QuizResultsViewModel
    {
        public int AttemptId { get; set; }
        public decimal Score { get; set; }
        public bool IsPassed { get; set; }
        public int CorrectAnswers { get; set; }
        public int TotalQuestions { get; set; }
        public int TimeTaken { get; set; }
        public bool IsTimeExceeded { get; set; }
        public int PassingScore { get; set; }
    }

    public class LeaderboardEntry
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public decimal BestScore { get; set; }
        public int Attempts { get; set; }
        public DateTime? LastAttempt { get; set; }
    }
}