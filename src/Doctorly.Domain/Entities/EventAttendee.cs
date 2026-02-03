using System;

namespace Doctorly.Domain.Entities
{
    public class EventAttendee
    {
        public Guid CalendarEventId { get; private set; }
        public CalendarEvent CalendarEvent { get; private set; }

        public Guid UserId { get; private set; }
        public User User { get; private set; }

        public AttendanceStatus Status { get; private set; }
        public DateTime RespondedAt { get; private set; }

        private EventAttendee() { }

        public EventAttendee(Guid calendarEventId, Guid userId)
        {
            CalendarEventId = calendarEventId;
            UserId = userId;
            Status = AttendanceStatus.Pending;
            RespondedAt = DateTime.UtcNow;
        }

        public void Accept()
        {
            Status = AttendanceStatus.Accepted;
            RespondedAt = DateTime.UtcNow;
        }

        public void Decline()
        {
            Status = AttendanceStatus.Declined;
            RespondedAt = DateTime.UtcNow;
        }

        public void MarkAsTentative()
        {
            Status = AttendanceStatus.Tentative;
            RespondedAt = DateTime.UtcNow;
        }
    }

    public enum AttendanceStatus
    {
        Pending = 0,
        Accepted = 1,
        Declined = 2,
        Tentative = 3
    }
}
