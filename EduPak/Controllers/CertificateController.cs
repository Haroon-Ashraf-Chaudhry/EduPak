using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EduSpark.Data;
using EduSpark.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;

namespace EduSpark.Controllers
{
    [Authorize]
    public class CertificateController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<CertificateController> _logger;

        public CertificateController(
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            ILogger<CertificateController> logger)
        {
            _context = context;
            _environment = environment;
            _logger = logger;
        }

        // GET: /Certificate/MyCertificates
        public async Task<IActionResult> MyCertificates()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                
                var certificates = await _context.Certificates
                    .Where(c => c.UserId == userId)
                    .Include(c => c.Course)
                    .OrderByDescending(c => c.IssuedAt)
                    .ToListAsync();

                return View(certificates);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading certificates");
                TempData["ErrorMessage"] = "Error loading certificates.";
                return View(new List<Certificate>());
            }
        }

        // GET: /Certificate/Download/5
        public async Task<IActionResult> Download(int id)
        {
            try
            {
                var certificate = await _context.Certificates
                    .Include(c => c.User)
                    .Include(c => c.Course)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (certificate == null)
                {
                    TempData["ErrorMessage"] = "Certificate not found.";
                    return RedirectToAction(nameof(MyCertificates));
                }

                // Check permission
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (certificate.UserId != userId && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You don't have permission to download this certificate.";
                    return RedirectToAction(nameof(MyCertificates));
                }

                // Generate PDF
                var pdfBytes = await GenerateCertificatePdf(certificate);

                // Update certificate with PDF URL if not already set
                if (string.IsNullOrEmpty(certificate.PdfUrl))
                {
                    var fileName = $"Certificate_{certificate.CertificateNumber}.pdf";
                    var filePath = Path.Combine(_environment.WebRootPath, "certificates", fileName);
                    
                    Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                    await System.IO.File.WriteAllBytesAsync(filePath, pdfBytes);
                    
                    certificate.PdfUrl = $"/certificates/{fileName}";
                    await _context.SaveChangesAsync();
                }

                return File(pdfBytes, "application/pdf", $"Certificate_{certificate.CertificateNumber}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating certificate");
                TempData["ErrorMessage"] = "Error generating certificate PDF.";
                return RedirectToAction(nameof(MyCertificates));
            }
        }

        // GET: /Certificate/Verify/{certificateNumber}
        [AllowAnonymous]
        public async Task<IActionResult> Verify(string id)
        {
            try
            {
                var certificate = await _context.Certificates
                    .Include(c => c.User)
                    .Include(c => c.Course)
                    .FirstOrDefaultAsync(c => c.CertificateNumber == id);

                if (certificate == null)
                {
                    ViewBag.IsValid = false;
                    ViewBag.Message = "Certificate not found or invalid.";
                    return View();
                }

                ViewBag.IsValid = true;
                ViewBag.Certificate = certificate;
                ViewBag.Message = "Certificate verified successfully!";

                return View(certificate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying certificate");
                ViewBag.IsValid = false;
                ViewBag.Message = "Error verifying certificate.";
                return View();
            }
        }

        private async Task<byte[]> GenerateCertificatePdf(Certificate certificate)
        {
            using var memoryStream = new MemoryStream();
            var document = new Document(PageSize.A4.Rotate(), 50, 50, 50, 50);
            var writer = PdfWriter.GetInstance(document, memoryStream);
            
            document.Open();
            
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
            
            var name = new Paragraph(certificate.User.FullName, nameFont)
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
            
            var course = new Paragraph(certificate.Course.Title, nameFont)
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
    }
}