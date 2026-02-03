using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Doctorly.Domain.Entities.Queue;

namespace Doctorly.Domain.Repositories
{
    public interface IQueueRepository
    {
        Task<QueueMessage> GetByIdAsync(Guid id);
        Task<IEnumerable<QueueMessage>> GetPendingMessagesAsync(int limit = 10);
        Task<QueueMessage> AddAsync(QueueMessage message);
        Task UpdateAsync(QueueMessage message);
        Task DeleteAsync(Guid id);
        Task<QueueHistory> AddHistoryAsync(QueueHistory history);
        Task<IEnumerable<QueueHistory>> GetHistoryByMessageIdAsync(Guid messageId);
        Task<FailedNotification> AddFailedNotificationAsync(FailedNotification notification);
        Task<IEnumerable<FailedNotification>> GetRetryableFailedNotificationsAsync();
        Task UpdateFailedNotificationAsync(FailedNotification notification);
    }
}
