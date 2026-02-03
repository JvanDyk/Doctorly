using System;
using System.Collections.Generic;

namespace Doctorly.Application.Commands
{
    public class UpdateEventCommand
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Location { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public List<Guid> AttendeeUserIds { get; set; }

        public UpdateEventCommand()
        {
            AttendeeUserIds = new List<Guid>();
        }
    }
}
