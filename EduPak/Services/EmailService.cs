using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Configuration;

namespace EduSpark.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string body);
        Task SendWelcomeEmailAsync(string toEmail, string userName);
        Task SendPasswordResetEmailAsync(string toEmail, string resetLink);
        Task SendCourseEnrollmentEmailAsync(string toEmail, string userName, string courseName);
        Task SendCertificateEmailAsync(string toEmail, string userName, string courseName, string certificateUrl);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                var emailSettings = _configuration.GetSection("EmailSettings");
                var message = new MimeMessage();
                
                message.From.Add(new MailboxAddress(
                    emailSettings["SenderName"], 
                    emailSettings["SenderEmail"]));
                message.To.Add(new MailboxAddress("", toEmail));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = body
                };

                message.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();
                await client.ConnectAsync(
                    emailSettings["SmtpServer"], 
                    int.Parse(emailSettings["Port"]), 
                    MailKit.Security.SecureSocketOptions.StartTls);
                
                await client.AuthenticateAsync(
                    emailSettings["Username"], 
                    emailSettings["Password"]);
                
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Email sent to {ToEmail}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending email to {ToEmail}", toEmail);
                throw;
            }
        }

        public async Task SendWelcomeEmailAsync(string toEmail, string userName)
        {
            var subject = "Welcome to EduSpark!";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Welcome to EduSpark, {userName}!</h2>
                    <p>We're excited to have you join our learning community.</p>
                    <p>Start your learning journey by exploring our courses.</p>
                    <br>
                    <p>Best regards,<br>The EduSpark Team</p>
                </body>
                </html>";

            await SendEmailAsync(toEmail, subject, body);
        }

        public async Task SendPasswordResetEmailAsync(string toEmail, string resetLink)
        {
            var subject = "Reset Your EduSpark Password";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Password Reset Request</h2>
                    <p>You requested to reset your password. Click the link below to proceed:</p>
                    <p><a href='{resetLink}' style='background-color: #4CAF50; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Reset Password</a></p>
                    <p>If you didn't request this, please ignore this email.</p>
                    <br>
                    <p>Best regards,<br>The EduSpark Team</p>
                </body>
                </html>";

            await SendEmailAsync(toEmail, subject, body);
        }

        public async Task SendCourseEnrollmentEmailAsync(string toEmail, string userName, string courseName)
        {
            var subject = $"You've Enrolled in {courseName}";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Congratulations, {userName}!</h2>
                    <p>You have successfully enrolled in the course: <strong>{courseName}</strong></p>
                    <p>Start learning now and unlock your potential!</p>
                    <br>
                    <p>Best regards,<br>The EduSpark Team</p>
                </body>
                </html>";

            await SendEmailAsync(toEmail, subject, body);
        }

        public async Task SendCertificateEmailAsync(string toEmail, string userName, string courseName, string certificateUrl)
        {
            var subject = $"Certificate of Completion: {courseName}";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Congratulations, {userName}!</h2>
                    <p>You have successfully completed the course: <strong>{courseName}</strong></p>
                    <p>Your certificate is ready for download:</p>
                    <p><a href='{certificateUrl}' style='background-color: #4CAF50; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Download Certificate</a></p>
                    <p>Share your achievement with your network!</p>
                    <br>
                    <p>Best regards,<br>The EduSpark Team</p>
                </body>
                </html>";

            await SendEmailAsync(toEmail, subject, body);
        }
    }
}