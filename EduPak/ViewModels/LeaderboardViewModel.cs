namespace EduSpark.ViewModels
{
    // Leaderboard ViewModels
    public class LeaderboardEntry
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public decimal BestScore { get; set; }
        public int Attempts { get; set; }
        public DateTime? LastAttempt { get; set; }
    }

    public class LeaderboardViewModel : BaseViewModel
    {
        public int QuizId { get; set; }
        public string QuizTitle { get; set; }
        public string CourseTitle { get; set; }
        public List<LeaderboardEntry> Entries { get; set; } = new List<LeaderboardEntry>();
    }
}