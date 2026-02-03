using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Doctorly.Domain.Entities.Queue;
using Doctorly.Domain.Repositories;
using Doctorly.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Doctorly.Infrastructure.Repositories
{
    public class QueueRepository : IQueueRepository
    {
        private readonly QueueDbContext _context;

        public QueueRepository(QueueDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<QueueMessage> GetByIdAsync(Guid id)
        {
            return await _context.QueueMessages.FindAsync(id);
        }

        public async Task<IEnumerable<QueueMessage>> GetPendingMessagesAsync(int limit = 10)
        {
            return await _context.QueueMessages
                .Where(m => m.Status == QueueStatus.Pending && m.ScheduledAt <= DateTime.UtcNow)
                .OrderBy(m => m.ScheduledAt)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<QueueMessage> AddAsync(QueueMessage message)
        {
            await _context.QueueMessages.AddAsync(message);
            await _context.SaveChangesAsync();
            return message;
        }

        public async Task UpdateAsync(QueueMessage message)
        {
            _context.QueueMessages.Update(message);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var message = await GetByIdAsync(id);
            if (message != null)
            {
                _context.QueueMessages.Remove(message);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<QueueHistory> AddHistoryAsync(QueueHistory history)
        {
            await _context.QueueHistory.AddAsync(history);
            await _context.SaveChangesAsync();
            return history;
        }

        public async Task<IEnumerable<QueueHistory>> GetHistoryByMessageIdAsync(Guid messageId)
        {
            return await _context.QueueHistory
                .Where(h => h.QueueMessageId == messageId)
                .OrderByDescending(h => h.ProcessedAt)
                .ToListAsync();
        }

        public async Task<FailedNotification> AddFailedNotificationAsync(FailedNotification notification)
        {
            await _context.FailedNotifications.AddAsync(notification);
            await _context.SaveChangesAsync();
            return notification;
        }

        public async Task<IEnumerable<FailedNotification>> GetRetryableFailedNotificationsAsync()
        {
            return await _context.FailedNotifications
                .Where(f => f.CanRetry)
                .OrderBy(f => f.LastFailedAt)
                .ToListAsync();
        }

        public async Task UpdateFailedNotificationAsync(FailedNotification notification)
        {
            _context.FailedNotifications.Update(notification);
            await _context.SaveChangesAsync();
        }
    }
}
