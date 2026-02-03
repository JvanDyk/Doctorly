using System;
using Doctorly.Domain.Common;

namespace Doctorly.Domain.Entities.Queue
{
    public class QueueMessage : BaseEntity
    {
        public string MessageType { get; set; }
        public string Payload { get; set; }
        public QueueStatus Status { get; set; }
        public int RetryCount { get; set; }
        public int MaxRetries { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public DateTime? ScheduledAt { get; set; }
        public string ErrorMessage { get; set; }
        public string StackTrace { get; set; }

        public QueueMessage()
        {
            Status = QueueStatus.Pending;
            RetryCount = 0;
            MaxRetries = 3;
            ScheduledAt = DateTime.UtcNow;
        }

        public QueueMessage(string messageType, string payload, int maxRetries = 3) : this()
        {
            MessageType = messageType;
            Payload = payload;
            MaxRetries = maxRetries;
        }

        public void MarkAsProcessing()
        {
            Status = QueueStatus.Processing;
            MarkAsUpdated();
        }

        public void MarkAsCompleted()
        {
            Status = QueueStatus.Completed;
            ProcessedAt = DateTime.UtcNow;
            MarkAsUpdated();
        }

        public void MarkAsFailed(string errorMessage, string stackTrace)
        {
            Status = QueueStatus.Failed;
            ErrorMessage = errorMessage;
            StackTrace = stackTrace;
            ProcessedAt = DateTime.UtcNow;
            MarkAsUpdated();
        }

        public void IncrementRetry()
        {
            RetryCount++;
            MarkAsUpdated();
        }

        public bool ShouldRetry()
        {
            return RetryCount < MaxRetries;
        }
    }

    public enum QueueStatus
    {
        Pending = 0,
        Processing = 1,
        Completed = 2,
        Failed = 3,
        Error = 4
    }
}
