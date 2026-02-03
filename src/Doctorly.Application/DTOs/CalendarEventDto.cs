using System;
using System.Collections.Generic;

namespace Doctorly.Application.DTOs
{
    public class CalendarEventDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Location { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public bool IsCancelled { get; set; }
        public UserDto Organizer { get; set; }
        public List<AttendeeDto> Attendees { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public CalendarEventDto()
        {
            Attendees = new List<AttendeeDto>();
        }
    }
}
