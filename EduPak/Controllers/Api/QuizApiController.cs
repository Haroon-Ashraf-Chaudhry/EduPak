using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace EduSpark.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class QuizApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public QuizApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("stats/{userId}")]
        public async Task<IActionResult> GetUserStats(string userId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId != userId && !User.IsInRole("Admin"))
                return Forbid();

            var stats = await _context.QuizAttempts
                .Where(qa => qa.UserId == userId)
                .GroupBy(qa => qa.QuizId)
                .Select(g => new
                {
                    QuizId = g.Key,
                    QuizTitle = g.First().Quiz.Title,
                    BestScore = g.Max(qa => qa.Score),
                    Attempts = g.Count(),
                    LastAttempt = g.Max(qa => qa.FinishedAt)
                })
                .ToListAsync();

            return Ok(stats);
        }

        [HttpGet("leaderboard/{quizId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetLeaderboard(int quizId)
        {
            var leaderboard = await _context.QuizAttempts
                .Where(qa => qa.QuizId == quizId && qa.FinishedAt != null)
                .GroupBy(qa => qa.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    UserName = g.First().User.FullName,
                    BestScore = g.Max(qa => qa.Score),
                    Attempts = g.Count(),
                    LastAttempt = g.Max(qa => qa.FinishedAt)
                })
                .OrderByDescending(x => x.BestScore)
                .Take(10)
                .ToListAsync();

            return Ok(leaderboard);
        }
    }
}