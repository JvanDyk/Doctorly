using System.Threading.Tasks;
using Doctorly.Domain.Services;
using Microsoft.Extensions.Logging;

namespace Doctorly.Infrastructure.Services
{
    public class EmailNotificationService : INotificationService
    {
        private readonly ILogger<EmailNotificationService> _logger;

        public EmailNotificationService(ILogger<EmailNotificationService> logger)
        {
            _logger = logger;
        }

        public Task SendEmailNotificationAsync(string recipientEmail, string subject, string notificationType, object data)
        {
            _logger.LogInformation(
                "Sending {NotificationType} notification to {RecipientEmail}: {Subject}",
                notificationType, recipientEmail, subject);

            return Task.CompletedTask;
        }
    }
}
