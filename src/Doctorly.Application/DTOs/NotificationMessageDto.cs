using System;

namespace Doctorly.Application.DTOs
{
    public class NotificationMessageDto
    {
        public Guid EventId { get; set; }
        public string EventTitle { get; set; }
        public string RecipientEmail { get; set; }
        public string RecipientName { get; set; }
        public string NotificationType { get; set; }
        public DateTime EventStartTime { get; set; }
        public DateTime EventEndTime { get; set; }
        public string Location { get; set; }
        public string OrganizerName { get; set; }
        public string OrganizerEmail { get; set; }
    }
}
