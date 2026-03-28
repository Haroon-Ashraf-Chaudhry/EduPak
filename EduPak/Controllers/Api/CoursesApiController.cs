using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;
using Microsoft.AspNetCore.Authorization;

namespace EduSpark.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CoursesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CoursesApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("categories")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _context.Courses
                .Where(c => c.IsPublished)
                .Select(c => c.Category)
                .Distinct()
                .ToListAsync();

            return Ok(categories);
        }

        [HttpGet("search")]
        [AllowAnonymous]
        public async Task<IActionResult> Search(string query, int limit = 10)
        {
            if (string.IsNullOrWhiteSpace(query))
                return Ok(new List<Course>());

            var courses = await _context.Courses
                .Where(c => c.IsPublished && 
                           (c.Title.Contains(query) || 
                            c.Description.Contains(query) || 
                            c.Category.Contains(query)))
                .Take(limit)
                .Select(c => new 
                { 
                    c.Id, 
                    c.Title, 
                    c.Description, 
                    c.Category, 
                    c.ImageUrl,
                    Instructor = c.Instructor.FullName 
                })
                .ToListAsync();

            return Ok(courses);
        }
    }
}