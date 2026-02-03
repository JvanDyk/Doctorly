using System;
using Doctorly.Domain.Common;

namespace Doctorly.Domain.Entities.Queue
{
    public class QueueHistory : BaseEntity
    {
        public Guid QueueMessageId { get; set; }
        public string MessageType { get; set; }
        public string Payload { get; set; }
        public QueueStatus Status { get; set; }
        public int RetryCount { get; set; }
        public DateTime ProcessedAt { get; set; }
        public string ErrorMessage { get; set; }
        public string StackTrace { get; set; }
        public long ProcessingTimeMs { get; set; }

        public QueueHistory()
        {
            ProcessedAt = DateTime.UtcNow;
        }

        public static QueueHistory FromQueueMessage(QueueMessage message, long processingTimeMs)
        {
            return new QueueHistory
            {
                QueueMessageId = message.Id,
                MessageType = message.MessageType,
                Payload = message.Payload,
                Status = message.Status,
                RetryCount = message.RetryCount,
                ProcessedAt = DateTime.UtcNow,
                ErrorMessage = message.ErrorMessage,
                StackTrace = message.StackTrace,
                ProcessingTimeMs = processingTimeMs
            };
        }
    }
}
