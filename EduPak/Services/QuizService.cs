using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;

namespace EduSpark.Services
{
    public interface IQuizService
    {
        Task<QuizAttempt> StartQuizAsync(int quizId, string userId);
        Task<QuizResult> SubmitQuizAsync(int attemptId, Dictionary<int, string> answers);
        Task<List<QuizAttempt>> GetUserQuizHistoryAsync(string userId);
        Task<QuizStatistics> GetQuizStatisticsAsync(int quizId);
        Task<bool> CheckQuizTimeLimitAsync(int attemptId);
    }

    public class QuizService : IQuizService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<QuizService> _logger;

        public QuizService(ApplicationDbContext context, ILogger<QuizService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<QuizAttempt> StartQuizAsync(int quizId, string userId)
        {
            try
            {
                var quiz = await _context.Quizzes
                    .Include(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .FirstOrDefaultAsync(q => q.Id == quizId);

                if (quiz == null)
                    throw new ArgumentException("Quiz not found");

                // Check enrollment
                var isEnrolled = await _context.Enrollments
                    .AnyAsync(e => e.UserId == userId && e.CourseId == quiz.Lesson.CourseId && e.IsActive);

                if (!isEnrolled)
                    throw new UnauthorizedAccessException("You must enroll in the course first");

                // Check attempt limit
                var attemptCount = await _context.QuizAttempts
                    .CountAsync(qa => qa.UserId == userId && qa.QuizId == quizId);

                if (attemptCount >= quiz.MaxAttempts)
                    throw new InvalidOperationException("Maximum attempts reached");

                var attempt = new QuizAttempt
                {
                    UserId = userId,
                    QuizId = quizId,
                    StartedAt = DateTime.UtcNow,
                    AttemptNumber = attemptCount + 1
                };

                _context.QuizAttempts.Add(attempt);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Quiz {QuizId} started by user {UserId}", quizId, userId);
                return attempt;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting quiz");
                throw;
            }
        }

        public async Task<QuizResult> SubmitQuizAsync(int attemptId, Dictionary<int, string> answers)
        {
            try
            {
                var attempt = await _context.QuizAttempts
                    .Include(qa => qa.Quiz)
                    .FirstOrDefaultAsync(qa => qa.Id == attemptId);

                if (attempt == null)
                    throw new ArgumentException("Quiz attempt not found");

                var quiz = attempt.Quiz;

                // Check time limit
                var timeTaken = (DateTime.UtcNow - attempt.StartedAt).TotalSeconds;
                if (quiz.TimeLimitSeconds > 0 && timeTaken > quiz.TimeLimitSeconds)
                {
                    attempt.TimeTakenSeconds = (int)timeTaken;
                    attempt.FinishedAt = DateTime.UtcNow;
                    attempt.IsTimeExceeded = true;
                    attempt.IsPassed = false;
                    
                    await _context.SaveChangesAsync();
                    
                    return new QuizResult 
                    { 
                        Attempt = attempt, 
                        IsTimeExceeded = true,
                        Message = "Time limit exceeded"
                    };
                }

                // Calculate score
                int correctAnswers = 0;
                int totalQuestions = 0;
                decimal totalMarks = 0;
                decimal obtainedMarks = 0;

                foreach (var answer in answers)
                {
                    var question = await _context.Questions
                        .Include(q => q.Choices)
                        .FirstOrDefaultAsync(q => q.Id == answer.Key);

                    if (question == null) continue;

                    totalQuestions++;
                    totalMarks += question.Marks;

                    var isCorrect = false;
                    decimal marksObtained = 0;

                    if (question.QuestionType == "MCQ" || question.QuestionType == "TrueFalse")
                    {
                        var selectedChoice = question.Choices?.FirstOrDefault(c => c.Id == int.Parse(answer.Value));
                        isCorrect = selectedChoice?.IsCorrect ?? false;
                    }
                    else if (question.QuestionType == "ShortAnswer")
                    {
                        // For short answers, compare with correct answer
                        var correctChoice = question.Choices?.FirstOrDefault(c => c.IsCorrect);
                        isCorrect = string.Equals(answer.Value?.Trim(), correctChoice?.ChoiceText?.Trim(), 
                            StringComparison.OrdinalIgnoreCase);
                    }

                    if (isCorrect)
                    {
                        correctAnswers++;
                        marksObtained = question.Marks;
                    }

                    // Save answer
                    var answerRecord = new Answer
                    {
                        AttemptId = attemptId,
                        QuestionId = question.Id,
                        AnswerText = answer.Value,
                        IsCorrect = isCorrect,
                        MarksObtained = marksObtained,
                        AnsweredAt = DateTime.UtcNow
                    };

                    _context.Answers.Add(answerRecord);
                    obtainedMarks += marksObtained;
                }

                // Calculate final score
                var scorePercentage = totalMarks > 0 ? (obtainedMarks / totalMarks) * 100 : 0;
                attempt.Score = scorePercentage;
                attempt.FinishedAt = DateTime.UtcNow;
                attempt.IsPassed = scorePercentage >= quiz.PassingScore;
                attempt.TimeTakenSeconds = (int)timeTaken;

                await _context.SaveChangesAsync();

                return new QuizResult
                {
                    Attempt = attempt,
                    CorrectAnswers = correctAnswers,
                    TotalQuestions = totalQuestions,
                    Score = scorePercentage,
                    IsPassed = attempt.IsPassed,
                    Message = attempt.IsPassed ? "Congratulations! You passed!" : "Try again!"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting quiz");
                throw;
            }
        }

        public async Task<List<QuizAttempt>> GetUserQuizHistoryAsync(string userId)
        {
            try
            {
                return await _context.QuizAttempts
                    .Where(qa => qa.UserId == userId)
                    .Include(qa => qa.Quiz)
                    .ThenInclude(q => q.Lesson)
                    .ThenInclude(l => l.Course)
                    .OrderByDescending(qa => qa.StartedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting quiz history");
                throw;
            }
        }

        public async Task<QuizStatistics> GetQuizStatisticsAsync(int quizId)
        {
            try
            {
                var attempts = await _context.QuizAttempts
                    .Where(qa => qa.QuizId == quizId && qa.FinishedAt != null)
                    .ToListAsync();

                if (!attempts.Any())
                    return new QuizStatistics();

                var stats = new QuizStatistics
                {
                    TotalAttempts = attempts.Count,
                    AverageScore = attempts.Average(a => a.Score) ?? 0,
                    PassRate = (attempts.Count(a => a.IsPassed) / (decimal)attempts.Count) * 100,
                    BestScore = attempts.Max(a => a.Score) ?? 0,
                    AverageTimeTaken = attempts.Average(a => a.TimeTakenSeconds)
                };

                return stats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting quiz statistics");
                throw;
            }
        }

        public async Task<bool> CheckQuizTimeLimitAsync(int attemptId)
        {
            try
            {
                var attempt = await _context.QuizAttempts
                    .Include(qa => qa.Quiz)
                    .FirstOrDefaultAsync(qa => qa.Id == attemptId);

                if (attempt == null || attempt.FinishedAt != null)
                    return false;

                var timeTaken = (DateTime.UtcNow - attempt.StartedAt).TotalSeconds;
                return attempt.Quiz.TimeLimitSeconds > 0 && timeTaken > attempt.Quiz.TimeLimitSeconds;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking quiz time limit");
                return false;
            }
        }
    }

    public class QuizResult
    {
        public QuizAttempt Attempt { get; set; }
        public int CorrectAnswers { get; set; }
        public int TotalQuestions { get; set; }
        public decimal Score { get; set; }
        public bool IsPassed { get; set; }
        public bool IsTimeExceeded { get; set; }
        public string Message { get; set; }
    }

    public class QuizStatistics
    {
        public int TotalAttempts { get; set; }
        public decimal AverageScore { get; set; }
        public decimal PassRate { get; set; }
        public decimal BestScore { get; set; }
        public double AverageTimeTaken { get; set; }
    }
}