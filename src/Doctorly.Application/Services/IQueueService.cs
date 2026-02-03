using System.Collections.Generic;
using System.Threading.Tasks;
using Doctorly.Application.DTOs;

namespace Doctorly.Application.Services
{
    public interface IQueueService
    {
        Task QueueNotificationAsync(NotificationMessageDto notification);
        Task QueueBatchNotificationsAsync(IEnumerable<NotificationMessageDto> notifications);
    }
}
