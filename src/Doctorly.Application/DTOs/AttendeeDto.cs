using System;

namespace Doctorly.Application.DTOs
{
    public class AttendeeDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public int Status { get; set; }
        public string StatusText { get; set; }
        public DateTime RespondedAt { get; set; }
    }
}
