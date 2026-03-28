using System.ComponentModel.DataAnnotations;

namespace EduSpark.ViewModels
{
    public class QuizViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; }

        public string Description { get; set; }

        [Range(0, 3600, ErrorMessage = "Time limit must be between 0 and 3600 seconds")]
        public int TimeLimitSeconds { get; set; } = 600;

        [Range(0, 100, ErrorMessage = "Passing score must be between 0 and 100")]
        public int PassingScore { get; set; } = 70;

        [Range(1, 10, ErrorMessage = "Max attempts must be between 1 and 10")]
        public int MaxAttempts { get; set; } = 3;

        public bool RandomizeQuestions { get; set; } = false;
        public bool ShowResultsImmediately { get; set; } = true;
        public bool AllowRetake { get; set; } = true;

        public int LessonId { get; set; }
        public List<QuestionViewModel> Questions { get; set; } = new List<QuestionViewModel>();
    }

    public class QuestionViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Question text is required")]
        public string QuestionText { get; set; }

        [Required(ErrorMessage = "Question type is required")]
        public string QuestionType { get; set; } // MCQ, TrueFalse, ShortAnswer

        public string Explanation { get; set; }

        [Range(0.1, 10, ErrorMessage = "Marks must be between 0.1 and 10")]
        public decimal Marks { get; set; } = 1.0M;

        [Range(1, 100, ErrorMessage = "Order must be between 1 and 100")]
        public int Order { get; set; }

        public bool IsActive { get; set; } = true;
        public List<ChoiceViewModel> Choices { get; set; } = new List<ChoiceViewModel>();
    }

    public class ChoiceViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Choice text is required")]
        [StringLength(500, ErrorMessage = "Choice text cannot exceed 500 characters")]
        public string ChoiceText { get; set; }

        public bool IsCorrect { get; set; } = false;

        [Range(1, 100, ErrorMessage = "Order must be between 1 and 100")]
        public int Order { get; set; }
    }

    public class QuizAttemptViewModel
    {
        public int Id { get; set; }
        public int QuizId { get; set; }
        public string UserId { get; set; }
        public decimal? Score { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public int TimeTakenSeconds { get; set; }
        public bool IsPassed { get; set; }
        public bool IsTimeExceeded { get; set; }
        public int AttemptNumber { get; set; }
        public QuizViewModel Quiz { get; set; }
        public List<AnswerViewModel> Answers { get; set; } = new List<AnswerViewModel>();
    }

    public class AnswerViewModel
    {
        public int Id { get; set; }
        public int QuestionId { get; set; }
        public int? SelectedChoiceId { get; set; }
        public string AnswerText { get; set; }
        public bool IsCorrect { get; set; }
        public decimal MarksObtained { get; set; }
        public DateTime AnsweredAt { get; set; }
        public QuestionViewModel Question { get; set; }
    }

    public class QuizSubmissionViewModel
    {
        [Required(ErrorMessage = "Quiz ID is required")]
        public int QuizId { get; set; }

        [Required(ErrorMessage = "Answers are required")]
        public Dictionary<int, string> Answers { get; set; } = new Dictionary<int, string>();
    }

    public class QuizResultViewModel
    {
        public int AttemptId { get; set; }
        public int QuizId { get; set; }
        public string QuizTitle { get; set; }
        public decimal Score { get; set; }
        public int TotalQuestions { get; set; }
        public int CorrectAnswers { get; set; }
        public int TimeTakenSeconds { get; set; }
        public int TimeLimitSeconds { get; set; }
        public bool IsPassed { get; set; }
        public bool IsTimeExceeded { get; set; }
        public int AttemptNumber { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public List<QuestionResultViewModel> QuestionResults { get; set; } = new List<QuestionResultViewModel>();
        public string PerformanceMessage { get; set; }
    }

    public class QuestionResultViewModel
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; }
        public string QuestionType { get; set; }
        public string UserAnswer { get; set; }
        public string CorrectAnswer { get; set; }
        public bool IsCorrect { get; set; }
        public decimal MarksObtained { get; set; }
        public decimal MaxMarks { get; set; }
        public string Explanation { get; set; }
        public List<string> Choices { get; set; } = new List<string>();
        public string SelectedChoiceText { get; set; }
    }

    public class QuizCreateViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "Lesson ID is required")]
        public int LessonId { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; }

        public string Description { get; set; }

        [Range(60, 3600, ErrorMessage = "Time limit must be between 1 minute and 1 hour")]
        public int TimeLimitSeconds { get; set; } = 600;

        [Range(0, 100, ErrorMessage = "Passing score must be between 0 and 100")]
        public int PassingScore { get; set; } = 70;

        [Range(1, 10, ErrorMessage = "Max attempts must be between 1 and 10")]
        public int MaxAttempts { get; set; } = 3;

        public bool RandomizeQuestions { get; set; } = false;
        public bool ShowResultsImmediately { get; set; } = true;
        public bool AllowRetake { get; set; } = true;

        public List<QuestionCreateViewModel> Questions { get; set; } = new List<QuestionCreateViewModel>();
    }

    public class QuestionCreateViewModel
    {
        [Required(ErrorMessage = "Question text is required")]
        public string QuestionText { get; set; }

        [Required(ErrorMessage = "Question type is required")]
        public string QuestionType { get; set; } // MCQ, TrueFalse, ShortAnswer, MultipleSelect

        public string Explanation { get; set; }

        [Range(0.1, 10, ErrorMessage = "Marks must be between 0.1 and 10")]
        public decimal Marks { get; set; } = 1.0M;

        [Range(1, 100, ErrorMessage = "Order must be between 1 and 100")]
        public int Order { get; set; }

        public List<ChoiceCreateViewModel> Choices { get; set; } = new List<ChoiceCreateViewModel>();
    }

    public class ChoiceCreateViewModel
    {
        [Required(ErrorMessage = "Choice text is required")]
        [StringLength(500, ErrorMessage = "Choice text cannot exceed 500 characters")]
        public string ChoiceText { get; set; }

        public bool IsCorrect { get; set; } = false;

        [Range(1, 100, ErrorMessage = "Order must be between 1 and 100")]
        public int Order { get; set; }
    }

    public class QuizEditViewModel : QuizCreateViewModel
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public int TotalAttempts { get; set; }
        public decimal AverageScore { get; set; }
    }

    public class QuizListViewModel : BaseViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int TimeLimitSeconds { get; set; }
        public int PassingScore { get; set; }
        public int MaxAttempts { get; set; }
        public int TotalQuestions { get; set; }
        public DateTime CreatedAt { get; set; }
        public string LessonTitle { get; set; }
        public string CourseTitle { get; set; }
        public bool IsActive { get; set; }
        public int TotalAttempts { get; set; }
        public decimal AverageScore { get; set; }
    }

    public class QuizStatisticsViewModel : BaseViewModel
    {
        public int QuizId { get; set; }
        public string QuizTitle { get; set; }
        public int TotalAttempts { get; set; }
        public int PassedAttempts { get; set; }
        public int FailedAttempts { get; set; }
        public decimal AverageScore { get; set; }
        public decimal HighestScore { get; set; }
        public decimal LowestScore { get; set; }
        public int AverageTimeTaken { get; set; }
        public List<ScoreDistributionViewModel> ScoreDistribution { get; set; } = new List<ScoreDistributionViewModel>();
        public List<QuizAttemptSummaryViewModel> RecentAttempts { get; set; } = new List<QuizAttemptSummaryViewModel>();
    }

    public class ScoreDistributionViewModel
    {
        public string ScoreRange { get; set; } // e.g., "0-10", "11-20", etc.
        public int Count { get; set; }
        public decimal Percentage { get; set; }
    }

    public class QuizAttemptSummaryViewModel
    {
        public int AttemptId { get; set; }
        public string UserName { get; set; }
        public string UserEmail { get; set; }
        public decimal Score { get; set; }
        public bool IsPassed { get; set; }
        public int TimeTakenSeconds { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public int AttemptNumber { get; set; }
    }

    public class QuizTakeViewModel : BaseViewModel
    {
        public int QuizId { get; set; }
        public string QuizTitle { get; set; }
        public string QuizDescription { get; set; }
        public int TimeLimitSeconds { get; set; }
        public int PassingScore { get; set; }
        public int MaxAttempts { get; set; }
        public int CurrentAttemptNumber { get; set; }
        public bool CanAttempt { get; set; }
        public string CannotAttemptReason { get; set; }
        public DateTime? LastAttemptFinishedAt { get; set; }
        public List<QuizQuestionViewModel> Questions { get; set; } = new List<QuizQuestionViewModel>();
    }

    public class QuizQuestionViewModel
    {
        public int Id { get; set; }
        public string QuestionText { get; set; }
        public string QuestionType { get; set; }
        public decimal Marks { get; set; }
        public int Order { get; set; }
        public List<QuizChoiceViewModel> Choices { get; set; } = new List<QuizChoiceViewModel>();
    }

    public class QuizChoiceViewModel
    {
        public int Id { get; set; }
        public string ChoiceText { get; set; }
        public int Order { get; set; }
    }

    public class LiveQuizViewModel : BaseViewModel
    {
        public int SessionId { get; set; }
        public int QuizId { get; set; }
        public string QuizTitle { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public int TimeLimitSeconds { get; set; }
        public bool IsActive { get; set; }
        public int TotalParticipants { get; set; }
        public int CurrentQuestionIndex { get; set; }
        public QuizQuestionViewModel CurrentQuestion { get; set; }
        public int TimeRemainingSeconds { get; set; }
        public List<LiveQuizParticipantViewModel> Leaderboard { get; set; } = new List<LiveQuizParticipantViewModel>();
    }

    public class LiveQuizParticipantViewModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public int Score { get; set; }
        public int CorrectAnswers { get; set; }
        public int TotalAnswers { get; set; }
        public bool IsConnected { get; set; }
        public DateTime JoinedAt { get; set; }
    }

    public class QuizSettingsViewModel : BaseViewModel
    {
        public int QuizId { get; set; }
        public string QuizTitle { get; set; }

        [Range(60, 3600, ErrorMessage = "Time limit must be between 1 minute and 1 hour")]
        public int TimeLimitSeconds { get; set; }

        [Range(0, 100, ErrorMessage = "Passing score must be between 0 and 100")]
        public int PassingScore { get; set; }

        [Range(1, 10, ErrorMessage = "Max attempts must be between 1 and 10")]
        public int MaxAttempts { get; set; }

        public bool RandomizeQuestions { get; set; }
        public bool ShowResultsImmediately { get; set; }
        public bool AllowRetake { get; set; }
        public bool IsActive { get; set; }
    }
}