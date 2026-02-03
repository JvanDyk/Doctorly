using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Doctorly.Application.DTOs;
using Doctorly.Application.Services;
using Doctorly.Domain.Entities.Queue;
using Doctorly.Domain.Repositories;

namespace Doctorly.Infrastructure.Services
{
    public class QueueService : IQueueService
    {
        private readonly IQueueRepository _queueRepository;

        public QueueService(IQueueRepository queueRepository)
        {
            _queueRepository = queueRepository ?? throw new ArgumentNullException(nameof(queueRepository));
        }

        public async Task QueueNotificationAsync(NotificationMessageDto notification)
        {
            var payload = JsonSerializer.Serialize(notification);

            var queueMessage = new QueueMessage(
                messageType: "EmailNotification",
                payload: payload,
                maxRetries: 3
            );

            await _queueRepository.AddAsync(queueMessage);
        }

        public async Task QueueBatchNotificationsAsync(IEnumerable<NotificationMessageDto> notifications)
        {
            if (notifications == null || !notifications.Any())
                return;

            var queueMessages = notifications.Select(notification => 
            {
                var payload = JsonSerializer.Serialize(notification);
                return new QueueMessage(
                    messageType: "EmailNotification",
                    payload: payload,
                    maxRetries: 3
                );
            }).ToList();

            foreach (var queueMessage in queueMessages)
            {
                await _queueRepository.AddAsync(queueMessage);
            }
        }
    }
}
