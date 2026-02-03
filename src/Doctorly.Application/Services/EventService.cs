using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Doctorly.Application.Commands;
using Doctorly.Application.DTOs;
using Doctorly.Application.Queries;
using Doctorly.Domain.Entities;
using Doctorly.Domain.Repositories;

namespace Doctorly.Application.Services
{
    public class EventService
    {
        private readonly ICalendarEventRepository _repository;
        private readonly IUserRepository _userRepository;
        private readonly IQueueService _queueService;

        public EventService(
            ICalendarEventRepository repository,
            IUserRepository userRepository,
            IQueueService queueService)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _queueService = queueService ?? throw new ArgumentNullException(nameof(queueService));
        }

        public async Task<CalendarEventDto> CreateEventAsync(CreateEventCommand command)
        {
            var organizer = await _userRepository.GetByIdAsync(command.OrganizerId);
            if (organizer == null)
                throw new InvalidOperationException($"Organizer with ID {command.OrganizerId} not found");

            var calendarEvent = new CalendarEvent(
                command.Title,
                command.Description,
                command.StartTime,
                command.EndTime,
                command.OrganizerId,
                command.Location
            );

            if (command.AttendeeUserIds != null && command.AttendeeUserIds.Any())
            {
                foreach (var userId in command.AttendeeUserIds)
                {
                    if (!await _userRepository.ExistsAsync(userId))
                        throw new InvalidOperationException($"Attendee with ID {userId} not found");

                    calendarEvent.AddAttendee(userId);
                }
            }

            var result = await _repository.AddAsync(calendarEvent);

            await QueueNotificationsForEventAsync(result, "EventCreated");

            return await MapToDtoAsync(result);
        }

        public async Task<CalendarEventDto> UpdateEventAsync(UpdateEventCommand command)
        {
            var calendarEvent = await _repository.GetByIdAsync(command.Id);
            if (calendarEvent == null)
                throw new InvalidOperationException($"Event with ID {command.Id} not found");

            calendarEvent.UpdateDetails(
                command.Title,
                command.Description,
                command.StartTime,
                command.EndTime,
                command.Location
            );

            var currentAttendeeIds = calendarEvent.Attendees.Select(a => a.UserId).ToList();
            var newAttendeeIds = command.AttendeeUserIds ?? new List<Guid>();

            var attendeesToRemove = currentAttendeeIds.Except(newAttendeeIds).ToList();
            foreach (var userId in attendeesToRemove)
            {
                calendarEvent.RemoveAttendee(userId);
            }

            var attendeesToAdd = newAttendeeIds.Except(currentAttendeeIds).ToList();
            foreach (var userId in attendeesToAdd)
            {
                if (!await _userRepository.ExistsAsync(userId))
                    throw new InvalidOperationException($"Attendee with ID {userId} not found");

                calendarEvent.AddAttendee(userId);
            }

            await _repository.UpdateAsync(calendarEvent);

            await QueueNotificationsForEventAsync(calendarEvent, "EventUpdated");

            return await MapToDtoAsync(calendarEvent);
        }

        public async Task DeleteEventAsync(DeleteEventCommand command)
        {
            var calendarEvent = await _repository.GetByIdAsync(command.Id);
            if (calendarEvent == null)
                throw new InvalidOperationException($"Event with ID {command.Id} not found");

            calendarEvent.Cancel();
            await _repository.UpdateAsync(calendarEvent);

            await QueueNotificationsForEventAsync(calendarEvent, "EventCancelled");
        }

        public async Task<CalendarEventDto> GetEventByIdAsync(GetEventByIdQuery query)
        {
            var calendarEvent = await _repository.GetByIdAsync(query.Id);
            if (calendarEvent == null)
                throw new InvalidOperationException($"Event with ID {query.Id} not found");

            return await MapToDtoAsync(calendarEvent);
        }

        public async Task<IEnumerable<CalendarEventDto>> GetAllEventsAsync(GetAllEventsQuery query)
        {
            IEnumerable<CalendarEvent> events;

            if (query.StartDate.HasValue && query.EndDate.HasValue)
            {
                events = await _repository.GetByDateRangeAsync(query.StartDate.Value, query.EndDate.Value);
            }
            else
            {
                events = await _repository.GetAllAsync();
            }

            var dtos = new List<CalendarEventDto>();
            foreach (var evt in events)
            {
                dtos.Add(await MapToDtoAsync(evt));
            }

            return dtos;
        }

        public async Task<IEnumerable<CalendarEventDto>> SearchEventsAsync(SearchEventsQuery query)
        {
            var events = await _repository.SearchAsync(query.SearchTerm);

            var dtos = new List<CalendarEventDto>();
            foreach (var evt in events)
            {
                dtos.Add(await MapToDtoAsync(evt));
            }

            return dtos;
        }

        public async Task RespondToEventAsync(RespondToEventCommand command)
        {
            var calendarEvent = await _repository.GetByIdAsync(command.EventId);
            if (calendarEvent == null)
                throw new InvalidOperationException($"Event with ID {command.EventId} not found");

            calendarEvent.RespondToInvitation(command.UserId, command.Status);
            await _repository.UpdateAsync(calendarEvent);

            var user = await _userRepository.GetByIdAsync(command.UserId);
            var statusText = command.Status == AttendanceStatus.Accepted ? "accepted" : 
                            command.Status == AttendanceStatus.Declined ? "declined" : "tentatively accepted";

            await _queueService.QueueNotificationAsync(new NotificationMessageDto
            {
                EventId = calendarEvent.Id,
                EventTitle = calendarEvent.Title,
                RecipientEmail = calendarEvent.Organizer.Email,
                RecipientName = calendarEvent.Organizer.FullName,
                NotificationType = $"InvitationResponse_{statusText}",
                EventStartTime = calendarEvent.StartTime,
                EventEndTime = calendarEvent.EndTime,
                Location = calendarEvent.Location,
                OrganizerName = user.FullName,
                OrganizerEmail = user.Email
            });
        }

        private async Task QueueNotificationsForEventAsync(CalendarEvent calendarEvent, string notificationType)
        {
            var organizer = await _userRepository.GetByIdAsync(calendarEvent.OrganizerId);

            var notifications = new List<NotificationMessageDto>
            {
                new NotificationMessageDto
                {
                    EventId = calendarEvent.Id,
                    EventTitle = calendarEvent.Title,
                    RecipientEmail = organizer.Email,
                    RecipientName = organizer.FullName,
                    NotificationType = notificationType,
                    EventStartTime = calendarEvent.StartTime,
                    EventEndTime = calendarEvent.EndTime,
                    Location = calendarEvent.Location,
                    OrganizerName = organizer.FullName,
                    OrganizerEmail = organizer.Email
                }
            };

            foreach (var attendee in calendarEvent.Attendees)
            {
                var user = await _userRepository.GetByIdAsync(attendee.UserId);
                if (user != null)
                {
                    notifications.Add(new NotificationMessageDto
                    {
                        EventId = calendarEvent.Id,
                        EventTitle = calendarEvent.Title,
                        RecipientEmail = user.Email,
                        RecipientName = user.FullName,
                        NotificationType = notificationType,
                        EventStartTime = calendarEvent.StartTime,
                        EventEndTime = calendarEvent.EndTime,
                        Location = calendarEvent.Location,
                        OrganizerName = organizer.FullName,
                        OrganizerEmail = organizer.Email
                    });
                }
            }

            await _queueService.QueueBatchNotificationsAsync(notifications);
        }

        private async Task<CalendarEventDto> MapToDtoAsync(CalendarEvent calendarEvent)
        {
            var organizer = calendarEvent.Organizer ?? await _userRepository.GetByIdAsync(calendarEvent.OrganizerId);

            return new CalendarEventDto
            {
                Id = calendarEvent.Id,
                Title = calendarEvent.Title,
                Description = calendarEvent.Description,
                Location = calendarEvent.Location,
                StartTime = calendarEvent.StartTime,
                EndTime = calendarEvent.EndTime,
                IsCancelled = calendarEvent.IsCancelled,
                Organizer = new UserDto
                {
                    Id = organizer.Id,
                    FullName = organizer.FullName,
                    Email = organizer.Email,
                    PhoneNumber = organizer.PhoneNumber,
                    CreatedAt = organizer.CreatedAt,
                    UpdatedAt = organizer.UpdatedAt
                },
                Attendees = calendarEvent.Attendees.Select(a => new AttendeeDto
                {
                    UserId = a.UserId,
                    FullName = a.User?.FullName ?? "Unknown",
                    Email = a.User?.Email ?? "unknown@example.com",
                    Status = (int)a.Status,
                    StatusText = a.Status.ToString(),
                    RespondedAt = a.RespondedAt
                }).ToList(),
                CreatedAt = calendarEvent.CreatedAt,
                UpdatedAt = calendarEvent.UpdatedAt
            };
        }
    }
}
