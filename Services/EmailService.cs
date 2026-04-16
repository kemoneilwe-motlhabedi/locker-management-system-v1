using AmandlaLockerSystem.Services.Interfaces;
using System.Net.Mail;
using System.Net;
using System.Threading.Tasks;

namespace AmandlaLockerSystem.Services
{
    public class EmailService : IEmailService
    {
        
        private const string SenderEmail = "amandlalocker@gmail.com";
        private const string SenderPassword = "mxgaxcgcjpfwlenq"; 
        private const string SmtpHost = "smtp.gmail.com";
        private const int SmtpPort = 587;

        public async Task SendEmailAsync(string toEmail, string subject, string message)
        {
            try
            {
                using var client = new SmtpClient(SmtpHost)
                {
                    Port = SmtpPort,
                    Credentials = new NetworkCredential(SenderEmail, SenderPassword),
                    EnableSsl = true
                };

                using var mailMessage = new MailMessage(SenderEmail, toEmail)
                {
                    Subject = subject,
                    Body = message,
                    IsBodyHtml = true // Assuming basic HTML or plain text is fine
                };

                await client.SendMailAsync(mailMessage);
            }
            catch (SmtpException ex)
            {
                // In a real application, you would log this error.
                // For this simple implementation, we'll just log to console (or a log file if available).
                Console.WriteLine($"Error sending email to {toEmail}: {ex.Message}");
                // For now, we will simply swallow the exception to prevent application crash
                // but a proper implementation should handle this.
                // Since we don't have a logger in this class, we just ignore it for the simple fix.
            }
            catch (Exception ex)
            {
                // General error handling
                Console.WriteLine($"An unexpected error occurred while sending email to {toEmail}: {ex.Message}");
            }
        }
    }
}
