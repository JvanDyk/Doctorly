using System;
using Doctorly.Domain.Common;

namespace Doctorly.Domain.Entities.Queue
{
    public class FailedNotification : BaseEntity
    {
        public Guid EventId { get; set; }
        public string RecipientEmail { get; set; }
        public string NotificationType { get; set; }
        public string Payload { get; set; }
        public int FailureCount { get; set; }
        public DateTime FirstFailedAt { get; set; }
        public DateTime LastFailedAt { get; set; }
        public string LastErrorMessage { get; set; }
        public string LastStackTrace { get; set; }
        public bool CanRetry { get; set; }

        public FailedNotification()
        {
            FirstFailedAt = DateTime.UtcNow;
            LastFailedAt = DateTime.UtcNow;
            FailureCount = 1;
            CanRetry = true;
        }

        public void RecordFailure(string errorMessage, string stackTrace)
        {
            FailureCount++;
            LastFailedAt = DateTime.UtcNow;
            LastErrorMessage = errorMessage;
            LastStackTrace = stackTrace;

            if (FailureCount >= 5)
            {
                CanRetry = false;
            }

            MarkAsUpdated();
        }
    }
}
