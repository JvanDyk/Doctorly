using System;

namespace Doctorly.Application.Queries
{
    public class GetAllEventsQuery
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
