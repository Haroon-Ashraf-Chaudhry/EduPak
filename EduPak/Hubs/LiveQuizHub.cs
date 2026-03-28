using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using EduSpark.Data;
using EduSpark.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace EduSpark.Hubs
{
    [Authorize]
    public class LiveQuizHub : Hub
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LiveQuizHub> _logger;
        private static readonly Dictionary<string, LiveQuizSession> _activeSessions = new();
        private static readonly Dictionary<string, string> _userConnections = new();

        public LiveQuizHub(ApplicationDbContext context, ILogger<LiveQuizHub> logger)
        {
            _context = context;
            _logger = logger;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            _userConnections[Context.ConnectionId] = userId;
            
            _logger.LogInformation("User {UserId} connected to LiveQuizHub", userId);
            await base.OnConnectedAsync();
        }

        public async Task CreateSession(string sessionName, int quizId)
        {
            try
            {
                var userId = Context.UserIdentifier;
                var user = await _context.Users.FindAsync(userId);
                
                if (user == null || (user.Role != "Instructor" && user.Role != "Admin"))
                {
                    await Clients.Caller.SendAsync("Error", "Only instructors can create live sessions");
                    return;
                }

                var sessionCode = GenerateSessionCode();
                var dbSession = new EduSpark.Models.LiveQuizSession
                {
                    QuizId = quizId,
                    InstructorId = userId,
                    SessionCode = sessionCode,
                    SessionName = sessionName,
                    IsActive = true
                };

                _context.LiveQuizSessions.Add(dbSession);
                await _context.SaveChangesAsync();

                var session = new LiveQuizSession
                {
                    Id = dbSession.Id,
                    QuizId = quizId,
                    InstructorId = userId,
                    SessionCode = sessionCode,
                    SessionName = sessionName,
                    CreatedAt = dbSession.CreatedAt,
                    IsActive = true,
                    Participants = new Dictionary<string, LiveQuizParticipant>()
                };

                await Groups.AddToGroupAsync(Context.ConnectionId, sessionCode);
                
                await Clients.Caller.SendAsync("SessionCreated", new
                {
                    sessionCode,
                    sessionName,
                    quizId,
                    createdAt = DateTime.UtcNow
                });

                _logger.LogInformation("Live quiz session {SessionCode} created by {UserId}", sessionCode, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating live quiz session");
                await Clients.Caller.SendAsync("Error", "Failed to create session");
            }
        }

        public async Task JoinSession(string sessionCode, string userName)
        {
            try
            {
                if (!_activeSessions.ContainsKey(sessionCode))
                {
                    await Clients.Caller.SendAsync("Error", "Session not found or inactive");
                    return;
                }

                var session = _activeSessions[sessionCode];
                var userId = Context.UserIdentifier;

                if (session.Participants.ContainsKey(userId))
                {
                    await Clients.Caller.SendAsync("Error", "Already joined this session");
                    return;
                }

                var participant = new LiveQuizParticipant
                {
                    UserId = userId,
                    UserName = userName,
                    Score = 0,
                    JoinedAt = DateTime.UtcNow
                };

                session.Participants[userId] = participant;
                
                await Groups.AddToGroupAsync(Context.ConnectionId, sessionCode);
                
                await Clients.Group(sessionCode).SendAsync("ParticipantJoined", new
                {
                    userId,
                    userName,
                    totalParticipants = session.Participants.Count
                });

                await Clients.Caller.SendAsync("JoinedSuccessfully", new
                {
                    sessionCode,
                    sessionName = session.SessionName,
                    instructorId = session.InstructorId,
                    totalParticipants = session.Participants.Count
                });

                _logger.LogInformation("User {UserId} joined session {SessionCode}", userId, sessionCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error joining live quiz session");
                await Clients.Caller.SendAsync("Error", "Failed to join session");
            }
        }

        public async Task StartQuiz(string sessionCode)
        {
            try
            {
                if (!_activeSessions.ContainsKey(sessionCode))
                {
                    await Clients.Caller.SendAsync("Error", "Session not found");
                    return;
                }

                var session = _activeSessions[sessionCode];
                var userId = Context.UserIdentifier;

                if (session.InstructorId != userId)
                {
                    await Clients.Caller.SendAsync("Error", "Only instructor can start the quiz");
                    return;
                }

                session.IsStarted = true;
                session.StartedAt = DateTime.UtcNow;
                
                // Get quiz questions
                var questions = await _context.Questions
                    .Where(q => q.QuizId == session.QuizId && q.IsActive)
                    .Include(q => q.Choices)
                    .OrderBy(q => q.Order)
                    .ToListAsync();

                session.Questions = questions;
                session.CurrentQuestionIndex = 0;

                await Clients.Group(sessionCode).SendAsync("QuizStarted", new
                {
                    sessionName = session.SessionName,
                    totalQuestions = questions.Count,
                    startedAt = DateTime.UtcNow
                });

                // Send first question
                if (questions.Any())
                {
                    await SendQuestion(sessionCode, 0);
                }

                _logger.LogInformation("Quiz started for session {SessionCode}", sessionCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting quiz");
                await Clients.Caller.SendAsync("Error", "Failed to start quiz");
            }
        }

        public async Task SubmitAnswer(string sessionCode, int questionId, string answer)
        {
            try
            {
                if (!_activeSessions.ContainsKey(sessionCode))
                {
                    await Clients.Caller.SendAsync("Error", "Session not found");
                    return;
                }

                var session = _activeSessions[sessionCode];
                var userId = Context.UserIdentifier;

                if (!session.Participants.ContainsKey(userId))
                {
                    await Clients.Caller.SendAsync("Error", "Not a participant in this session");
                    return;
                }

                var participant = session.Participants[userId];
                
                // Check if already answered this question
                if (participant.Answers.ContainsKey(questionId))
                {
                    await Clients.Caller.SendAsync("Error", "Already answered this question");
                    return;
                }

                var question = session.Questions.FirstOrDefault(q => q.Id == questionId);
                if (question == null)
                {
                    await Clients.Caller.SendAsync("Error", "Question not found");
                    return;
                }

                var isCorrect = false;
                if (question.QuestionType == "MCQ" || question.QuestionType == "TrueFalse")
                {
                    var correctChoice = question.Choices.FirstOrDefault(c => c.IsCorrect);
                    isCorrect = correctChoice != null && answer == correctChoice.Id.ToString();
                }
                else if (question.QuestionType == "ShortAnswer")
                {
                    var correctChoice = question.Choices.FirstOrDefault(c => c.IsCorrect);
                    isCorrect = correctChoice != null && 
                               string.Equals(answer.Trim(), correctChoice.ChoiceText.Trim(), 
                                   StringComparison.OrdinalIgnoreCase);
                }

                participant.Answers[questionId] = new ParticipantAnswer
                {
                    QuestionId = questionId,
                    Answer = answer,
                    IsCorrect = isCorrect,
                    SubmittedAt = DateTime.UtcNow
                };

                if (isCorrect)
                {
                    participant.Score += question.Marks;
                    participant.CorrectAnswers++;
                }

                await Clients.Caller.SendAsync("AnswerSubmitted", new
                {
                    questionId,
                    isCorrect,
                    score = participant.Score
                });

                // Update leaderboard
                await UpdateLeaderboard(sessionCode);

                _logger.LogInformation("Answer submitted by {UserId} for question {QuestionId}", userId, questionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting answer");
                await Clients.Caller.SendAsync("Error", "Failed to submit answer");
            }
        }

        public async Task NextQuestion(string sessionCode)
        {
            try
            {
                if (!_activeSessions.ContainsKey(sessionCode))
                {
                    await Clients.Caller.SendAsync("Error", "Session not found");
                    return;
                }

                var session = _activeSessions[sessionCode];
                var userId = Context.UserIdentifier;

                if (session.InstructorId != userId)
                {
                    await Clients.Caller.SendAsync("Error", "Only instructor can control the quiz");
                    return;
                }

                session.CurrentQuestionIndex++;
                
                if (session.CurrentQuestionIndex < session.Questions.Count)
                {
                    await SendQuestion(sessionCode, session.CurrentQuestionIndex);
                }
                else
                {
                    await EndQuiz(sessionCode);
                }

                _logger.LogInformation("Moving to next question in session {SessionCode}", sessionCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error moving to next question");
                await Clients.Caller.SendAsync("Error", "Failed to move to next question");
            }
        }

        public async Task EndQuiz(string sessionCode)
        {
            try
            {
                if (!_activeSessions.ContainsKey(sessionCode))
                {
                    await Clients.Caller.SendAsync("Error", "Session not found");
                    return;
                }

                var session = _activeSessions[sessionCode];
                session.IsEnded = true;
                session.EndedAt = DateTime.UtcNow;

                // Save results to database
                await SaveSessionResults(session);

                await Clients.Group(sessionCode).SendAsync("QuizEnded", new
                {
                    finalLeaderboard = GetLeaderboard(session),
                    totalQuestions = session.Questions.Count,
                    endedAt = DateTime.UtcNow
                });

                _activeSessions.Remove(sessionCode);

                _logger.LogInformation("Quiz ended for session {SessionCode}", sessionCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ending quiz");
                await Clients.Caller.SendAsync("Error", "Failed to end quiz");
            }
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            var userId = Context.UserIdentifier;
            var connectionId = Context.ConnectionId;

            // Remove user from active sessions
            foreach (var session in _activeSessions.Values)
            {
                if (session.Participants.ContainsKey(userId))
                {
                    session.Participants.Remove(userId);
                    await Clients.Group(session.SessionCode).SendAsync("ParticipantLeft", new
                    {
                        userId,
                        totalParticipants = session.Participants.Count
                    });
                }
            }

            _userConnections.Remove(connectionId);
            
            _logger.LogInformation("User {UserId} disconnected from LiveQuizHub", userId);
            await base.OnDisconnectedAsync(exception);
        }

        private async Task SendQuestion(string sessionCode, int questionIndex)
        {
            var session = _activeSessions[sessionCode];
            var question = session.Questions[questionIndex];

            var questionData = new
            {
                question.Id,
                question.QuestionText,
                question.QuestionType,
                question.Marks,
                Choices = question.QuestionType == "MCQ" || question.QuestionType == "TrueFalse" 
                    ? question.Choices.Select(c => new { c.Id, c.ChoiceText }).ToList()
                    : null,
                questionIndex = questionIndex + 1,
                totalQuestions = session.Questions.Count,
                timeLimit = 30 // 30 seconds per question
            };

            await Clients.Group(sessionCode).SendAsync("NewQuestion", questionData);
        }

        private async Task UpdateLeaderboard(string sessionCode)
        {
            var session = _activeSessions[sessionCode];
            var leaderboard = GetLeaderboard(session);

            await Clients.Group(sessionCode).SendAsync("LeaderboardUpdated", leaderboard);
        }

        private List<object> GetLeaderboard(LiveQuizSession session)
        {
            return session.Participants.Values
                .OrderByDescending(p => p.Score)
                .ThenBy(p => p.Answers.Values.Count(a => a.IsCorrect))
                .Select((p, index) => new
                {
                    rank = index + 1,
                    userName = p.UserName,
                    score = p.Score,
                    correctAnswers = p.CorrectAnswers,
                    totalAnswers = p.Answers.Count
                })
                .ToList<object>();
        }

        private async Task SaveSessionResults(LiveQuizSession session)
        {
            try
            {
                var dbSession = await _context.LiveQuizSessions
                    .FirstOrDefaultAsync(s => s.Id == session.Id);

                if (dbSession != null)
                {
                    dbSession.IsEnded = true;
                    dbSession.EndedAt = session.EndedAt;

                    // Save participant results
                    foreach (var participant in session.Participants.Values)
                    {
                        var dbParticipant = new EduSpark.Models.LiveQuizParticipant
                        {
                            SessionId = session.Id,
                            UserId = participant.UserId,
                            Score = (int)participant.Score,
                            CorrectAnswers = participant.CorrectAnswers,
                            JoinedAt = participant.JoinedAt
                        };

                        _context.LiveQuizParticipants.Add(dbParticipant);
                    }

                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving session results");
            }
        }

        private string GenerateSessionCode()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var random = new Random();
            return new string(Enumerable.Repeat(chars, 6)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }
    }

    // Internal classes for session management
    internal class LiveQuizSession
    {
        public int Id { get; set; }
        public string SessionCode { get; set; }
        public string SessionName { get; set; }
        public int QuizId { get; set; }
        public string InstructorId { get; set; }
        public bool IsActive { get; set; }
        public bool IsStarted { get; set; }
        public bool IsEnded { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public int CurrentQuestionIndex { get; set; }
        public List<Question> Questions { get; set; }
        public Dictionary<string, LiveQuizParticipant> Participants { get; set; }
    }

    internal class LiveQuizParticipant
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public decimal Score { get; set; }
        public int CorrectAnswers { get; set; }
        public DateTime JoinedAt { get; set; }
        public Dictionary<int, ParticipantAnswer> Answers { get; set; } = new();
    }

    internal class ParticipantAnswer
    {
        public int QuestionId { get; set; }
        public string Answer { get; set; }
        public bool IsCorrect { get; set; }
        public DateTime SubmittedAt { get; set; }
    }
}