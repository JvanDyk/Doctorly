using System;
using Doctorly.Domain.Entities;

namespace Doctorly.Application.Commands
{
    public class RespondToEventCommand
    {
        public Guid EventId { get; set; }
        public Guid UserId { get; set; }
        public AttendanceStatus Status { get; set; }
    }
}
