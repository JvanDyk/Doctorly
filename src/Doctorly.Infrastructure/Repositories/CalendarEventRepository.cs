using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Doctorly.Domain.Entities;
using Doctorly.Domain.Repositories;
using Doctorly.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Doctorly.Infrastructure.Repositories
{
    public class CalendarEventRepository : ICalendarEventRepository
    {
        private readonly DoctorlyDbContext _context;

        public CalendarEventRepository(DoctorlyDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<CalendarEvent> GetByIdAsync(Guid id)
        {
            return await _context.CalendarEvents
                .Include(e => e.Organizer)
                .Include(e => e.Attendees)
                    .ThenInclude(a => a.User)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<IEnumerable<CalendarEvent>> GetAllAsync()
        {
            return await _context.CalendarEvents
                .Include(e => e.Organizer)
                .Include(e => e.Attendees)
                    .ThenInclude(a => a.User)
                .Where(e => !e.IsCancelled)
                .OrderBy(e => e.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<CalendarEvent>> SearchAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetAllAsync();

            var lowerSearchTerm = searchTerm.ToLower();

            return await _context.CalendarEvents
                .Include(e => e.Organizer)
                .Include(e => e.Attendees)
                    .ThenInclude(a => a.User)
                .Where(e => !e.IsCancelled &&
                    (e.Title.ToLower().Contains(lowerSearchTerm) ||
                     (e.Description != null && e.Description.ToLower().Contains(lowerSearchTerm)) ||
                     (e.Location != null && e.Location.ToLower().Contains(lowerSearchTerm))))
                .OrderBy(e => e.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<CalendarEvent>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.CalendarEvents
                .Include(e => e.Organizer)
                .Include(e => e.Attendees)
                    .ThenInclude(a => a.User)
                .Where(e => !e.IsCancelled &&
                    e.StartTime >= startDate &&
                    e.EndTime <= endDate)
                .OrderBy(e => e.StartTime)
                .ToListAsync();
        }

        public async Task<CalendarEvent> AddAsync(CalendarEvent calendarEvent)
        {
            await _context.CalendarEvents.AddAsync(calendarEvent);
            await _context.SaveChangesAsync();
            return calendarEvent;
        }

        public async Task UpdateAsync(CalendarEvent calendarEvent)
        {
            _context.CalendarEvents.Update(calendarEvent);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var calendarEvent = await GetByIdAsync(id);
            if (calendarEvent != null)
            {
                _context.CalendarEvents.Remove(calendarEvent);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> ExistsAsync(Guid id)
        {
            return await _context.CalendarEvents.AnyAsync(e => e.Id == id);
        }
    }
}
