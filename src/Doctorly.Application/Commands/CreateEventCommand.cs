using System;
using System.Collections.Generic;

namespace Doctorly.Application.Commands
{
    public class CreateEventCommand
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string Location { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public Guid OrganizerId { get; set; }
        public List<Guid> AttendeeUserIds { get; set; }

        public CreateEventCommand()
        {
            AttendeeUserIds = new List<Guid>();
        }
    }
}
