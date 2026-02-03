using System;
using System.Collections.Generic;
using System.Linq;
using Doctorly.Domain.Common;

namespace Doctorly.Domain.Entities
{
    public class CalendarEvent : BaseEntity
    {
        public string Title { get; private set; }
        public string Description { get; private set; }
        public string Location { get; private set; }
        public DateTime StartTime { get; private set; }
        public DateTime EndTime { get; private set; }
        public bool IsCancelled { get; private set; }

        public Guid OrganizerId { get; private set; }
        public User Organizer { get; private set; }

        private readonly List<EventAttendee> _attendees;
        public IReadOnlyCollection<EventAttendee> Attendees => _attendees.AsReadOnly();

        private CalendarEvent()
        {
            _attendees = new List<EventAttendee>();
        }

        public CalendarEvent(string title, string description, DateTime startTime, DateTime endTime, Guid organizerId, string location = null) : this()
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Title cannot be empty", nameof(title));

            if (endTime <= startTime)
                throw new ArgumentException("End time must be after start time");

            if (organizerId == Guid.Empty)
                throw new ArgumentException("Organizer ID is required", nameof(organizerId));

            Title = title;
            Description = description;
            StartTime = startTime;
            EndTime = endTime;
            OrganizerId = organizerId;
            Location = location;
            IsCancelled = false;
        }

        public void UpdateDetails(string title, string description, DateTime startTime, DateTime endTime, string location = null)
        {
            if (IsCancelled)
                throw new InvalidOperationException("Cannot update a cancelled event");

            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Title cannot be empty", nameof(title));

            if (endTime <= startTime)
                throw new ArgumentException("End time must be after start time");

            Title = title;
            Description = description;
            StartTime = startTime;
            EndTime = endTime;
            Location = location;

            MarkAsUpdated();
        }

        public void AddAttendee(Guid userId)
        {
            if (userId == Guid.Empty)
                throw new ArgumentException("User ID is required", nameof(userId));

            if (IsCancelled)
                throw new InvalidOperationException("Cannot add attendees to a cancelled event");

            if (_attendees.Any(a => a.UserId == userId))
                throw new InvalidOperationException("User is already an attendee");

            var attendee = new EventAttendee(Id, userId);
            _attendees.Add(attendee);
            MarkAsUpdated();
        }

        public void RemoveAttendee(Guid userId)
        {
            if (userId == Guid.Empty)
                throw new ArgumentException("User ID is required", nameof(userId));

            if (IsCancelled)
                throw new InvalidOperationException("Cannot remove attendees from a cancelled event");

            var attendee = _attendees.FirstOrDefault(a => a.UserId == userId);
            if (attendee != null)
            {
                _attendees.Remove(attendee);
                MarkAsUpdated();
            }
        }

        public void RespondToInvitation(Guid userId, AttendanceStatus status)
        {
            if (IsCancelled)
                throw new InvalidOperationException("Cannot respond to a cancelled event");

            var attendee = _attendees.FirstOrDefault(a => a.UserId == userId);
            if (attendee == null)
                throw new InvalidOperationException("User is not an attendee");

            switch (status)
            {
                case AttendanceStatus.Accepted:
                    attendee.Accept();
                    break;
                case AttendanceStatus.Declined:
                    attendee.Decline();
                    break;
                case AttendanceStatus.Tentative:
                    attendee.MarkAsTentative();
                    break;
            }

            MarkAsUpdated();
        }

        public void Cancel()
        {
            if (IsCancelled)
                throw new InvalidOperationException("Event is already cancelled");

            IsCancelled = true;
            MarkAsUpdated();
        }
    }
}
