using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Doctorly.Application.DTOs;
using Doctorly.Domain.Entities.Queue;
using Doctorly.Domain.Repositories;
using Doctorly.Domain.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Doctorly.Infrastructure.Services
{
    public class QueueProcessorService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<QueueProcessorService> _logger;

        public QueueProcessorService(
            IServiceProvider serviceProvider,
            ILogger<QueueProcessorService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Queue Processor Service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var queueRepository = scope.ServiceProvider.GetRequiredService<IQueueRepository>();
                        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

                        var pendingMessages = await queueRepository.GetPendingMessagesAsync(10);

                        foreach (var message in pendingMessages)
                        {
                            if (stoppingToken.IsCancellationRequested)
                                break;

                            await ProcessMessageAsync(message, queueRepository, notificationService);
                        }
                    }

                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in queue processor");
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
            }

            _logger.LogInformation("Queue Processor Service stopped");
        }

        private async Task ProcessMessageAsync(
            QueueMessage message,
            IQueueRepository queueRepository,
            INotificationService notificationService)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                message.MarkAsProcessing();
                await queueRepository.UpdateAsync(message);

                var notification = JsonSerializer.Deserialize<NotificationMessageDto>(message.Payload);

                switch (message.MessageType)
                {
                    case "EmailNotification":
                        await notificationService.SendEmailNotificationAsync(
                            notification.RecipientEmail,
                            notification.EventTitle,
                            notification.NotificationType,
                            notification);
                        break;

                    default:
                        throw new InvalidOperationException($"Unknown message type: {message.MessageType}");
                }

                message.MarkAsCompleted();
                await queueRepository.UpdateAsync(message);

                stopwatch.Stop();
                var history = QueueHistory.FromQueueMessage(message, stopwatch.ElapsedMilliseconds);
                await queueRepository.AddHistoryAsync(history);

                _logger.LogInformation("Processed message {MessageId} in {ElapsedMs}ms", 
                    message.Id, stopwatch.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                _logger.LogError(ex, "Failed to process message {MessageId}", message.Id);

                message.IncrementRetry();
                message.MarkAsFailed(ex.Message, ex.StackTrace);

                if (message.ShouldRetry())
                {
                    message.Status = QueueStatus.Pending;
                    message.ScheduledAt = DateTime.UtcNow.AddMinutes(Math.Pow(2, message.RetryCount));
                    _logger.LogWarning("Message {MessageId} will be retried (attempt {RetryCount}/{MaxRetries})",
                        message.Id, message.RetryCount, message.MaxRetries);
                }
                else
                {
                    message.Status = QueueStatus.Error;
                    _logger.LogError("Message {MessageId} exceeded max retries and moved to error queue", message.Id);

                    var notification = JsonSerializer.Deserialize<NotificationMessageDto>(message.Payload);
                    await queueRepository.AddFailedNotificationAsync(new FailedNotification
                    {
                        EventId = notification.EventId,
                        RecipientEmail = notification.RecipientEmail,
                        NotificationType = notification.NotificationType,
                        Payload = message.Payload,
                        LastErrorMessage = ex.Message,
                        LastStackTrace = ex.StackTrace
                    });
                }

                await queueRepository.UpdateAsync(message);

                var history = QueueHistory.FromQueueMessage(message, stopwatch.ElapsedMilliseconds);
                await queueRepository.AddHistoryAsync(history);
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Queue Processor Service is stopping, processing remaining messages...");

            using (var scope = _serviceProvider.CreateScope())
            {
                var queueRepository = scope.ServiceProvider.GetRequiredService<IQueueRepository>();

                var processingMessages = (await queueRepository.GetPendingMessagesAsync(100))
                    .Where(m => m.Status == QueueStatus.Processing);

                foreach (var message in processingMessages)
                {
                    message.Status = QueueStatus.Error;
                    message.ErrorMessage = "Service shutdown while processing";
                    await queueRepository.UpdateAsync(message);

                    _logger.LogWarning("Message {MessageId} moved to error queue due to service shutdown", message.Id);
                }
            }

            await base.StopAsync(cancellationToken);
        }
    }
}
