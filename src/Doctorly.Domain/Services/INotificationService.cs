using System.Threading.Tasks;

namespace Doctorly.Domain.Services
{
    public interface INotificationService
    {
        Task SendEmailNotificationAsync(string recipientEmail, string subject, string notificationType, object data);
    }
}
