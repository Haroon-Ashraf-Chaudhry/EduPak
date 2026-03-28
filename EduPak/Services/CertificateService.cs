using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;

namespace EduSpark.Services
{
    public interface ICertificateService
    {
        Task<byte[]> GenerateCertificatePdf(Certificate certificate);
        Task<bool> IssueCertificate(string userId, int courseId);
        Task<bool> VerifyCertificate(string certificateNumber);
    }

    public class CertificateService : ICertificateService
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<CertificateService> _logger;

        public CertificateService(
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            ILogger<CertificateService> logger)
        {
            _context = context;
            _environment = environment;
            _logger = logger;
        }

        public async Task<byte[]> GenerateCertificatePdf(Certificate certificate)
        {
            try
            {
                using var memoryStream = new MemoryStream();
                var document = new Document(PageSize.A4.Rotate(), 50, 50, 50, 50);
                var writer = PdfWriter.GetInstance(document, memoryStream);
                
                document.Open();
                
                // Add background
                var bgPath = Path.Combine(_environment.WebRootPath, "images", "certificate-bg.jpg");
                if (File.Exists(bgPath))
                {
                    var bgImage = Image.GetInstance(bgPath);
                    bgImage.ScaleToFit(document.PageSize.Width, document.PageSize.Height);
                    bgImage.SetAbsolutePosition(0, 0);
                    document.Add(bgImage);
                }

                // Add content
                var titleFont = FontFactory.GetFont("Arial", 48, Font.BOLD, BaseColor.BLUE);
                var normalFont = FontFactory.GetFont("Arial", 24, Font.NORMAL, BaseColor.BLACK);
                var smallFont = FontFactory.GetFont("Arial", 18, Font.NORMAL, BaseColor.DARK_GRAY);
                var nameFont = FontFactory.GetFont("Arial", 36, Font.BOLD, BaseColor.DARK_GRAY);

                // Certificate title
                var title = new Paragraph("Certificate of Completion", titleFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingBefore = 150
                };
                document.Add(title);
                
                // Awarded to
                var awardedTo = new Paragraph("This certifies that", normalFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingBefore = 50
                };
                document.Add(awardedTo);
                
                var userName = await _context.Users
                    .Where(u => u.Id == certificate.UserId)
                    .Select(u => u.FullName)
                    .FirstOrDefaultAsync();
                
                var name = new Paragraph(userName, nameFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingBefore = 10
                };
                document.Add(name);
                
                // Course completion
                var completionText = new Paragraph(
                    "has successfully completed the course", normalFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingBefore = 20
                };
                document.Add(completionText);
                
                var courseName = await _context.Courses
                    .Where(c => c.Id == certificate.CourseId)
                    .Select(c => c.Title)
                    .FirstOrDefaultAsync();
                
                var course = new Paragraph(courseName, nameFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingBefore = 10
                };
                document.Add(course);
                
                // Date and certificate number
                var details = new Paragraph(
                    $"Date of Completion: {certificate.IssuedAt:dd MMMM yyyy}\n" +
                    $"Certificate Number: {certificate.CertificateNumber}", 
                    smallFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingBefore = 100
                };
                document.Add(details);
                
                document.Close();
                return memoryStream.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating certificate PDF");
                throw;
            }
        }

        public async Task<bool> IssueCertificate(string userId, int courseId)
        {
            try
            {
                // Check if certificate already exists
                var existingCertificate = await _context.Certificates
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.CourseId == courseId);
                
                if (existingCertificate != null)
                    return true;

                // Check if user has completed all requirements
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

                // Issue certificate if all quizzes passed
                if (userPassedQuizzes >= courseQuizzes.Count)
                {
                    var certificate = new Certificate
                    {
                        UserId = userId,
                        CourseId = courseId,
                        CertificateNumber = GenerateCertificateNumber(),
                        IssuedAt = DateTime.UtcNow,
                        IsVerified = true
                    };

                    _context.Certificates.Add(certificate);
                    await _context.SaveChangesAsync();
                    
                    // Generate PDF
                    var pdfBytes = await GenerateCertificatePdf(certificate);
                    var fileName = $"Certificate_{certificate.CertificateNumber}.pdf";
                    var filePath = Path.Combine(_environment.WebRootPath, "certificates", fileName);
                    
                    Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                    await System.IO.File.WriteAllBytesAsync(filePath, pdfBytes);
                    
                    certificate.PdfUrl = $"/certificates/{fileName}";
                    await _context.SaveChangesAsync();
                    
                    return true;
                }
                
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error issuing certificate");
                return false;
            }
        }

        public async Task<bool> VerifyCertificate(string certificateNumber)
        {
            try
            {
                var certificate = await _context.Certificates
                    .FirstOrDefaultAsync(c => c.CertificateNumber == certificateNumber);
                
                return certificate != null && certificate.IsVerified;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying certificate");
                return false;
            }
        }

        private string GenerateCertificateNumber()
        {
            return $"EDU-{Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper()}";
        }
    }
}