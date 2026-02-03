using System;
using System.Collections.Generic;
using Doctorly.Domain.Common;

namespace Doctorly.Domain.Entities
{
    public class User : BaseEntity
    {
        public string FullName { get; private set; }
        public string Email { get; private set; }
        public string PhoneNumber { get; private set; }

        private readonly List<CalendarEvent> _organizedEvents;
        public IReadOnlyCollection<CalendarEvent> OrganizedEvents => _organizedEvents.AsReadOnly();

        private readonly List<EventAttendee> _attendingEvents;
        public IReadOnlyCollection<EventAttendee> AttendingEvents => _attendingEvents.AsReadOnly();

        private User()
        {
            _organizedEvents = new List<CalendarEvent>();
            _attendingEvents = new List<EventAttendee>();
        }

        public User(string fullName, string email, string phoneNumber = null) : this()
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new ArgumentException("Full name is required", nameof(fullName));

            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email is required", nameof(email));

            if (!IsValidEmail(email))
                throw new ArgumentException("Invalid email format", nameof(email));

            FullName = fullName;
            Email = email.ToLower();
            PhoneNumber = phoneNumber;
        }

        public void UpdateProfile(string fullName, string phoneNumber)
        {
            if (!string.IsNullOrWhiteSpace(fullName))
                FullName = fullName;

            PhoneNumber = phoneNumber;
            MarkAsUpdated();
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
    }
}
