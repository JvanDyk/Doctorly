using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Doctorly.Domain.Entities;

namespace Doctorly.Domain.Repositories
{
    public interface ICalendarEventRepository
    {
        Task<CalendarEvent> GetByIdAsync(Guid id);
        Task<IEnumerable<CalendarEvent>> GetAllAsync();
        Task<IEnumerable<CalendarEvent>> SearchAsync(string searchTerm);
        Task<IEnumerable<CalendarEvent>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<CalendarEvent> AddAsync(CalendarEvent calendarEvent);
        Task UpdateAsync(CalendarEvent calendarEvent);
        Task DeleteAsync(Guid id);
        Task<bool> ExistsAsync(Guid id);
    }
}
