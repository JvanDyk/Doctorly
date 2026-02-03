using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Doctorly.Application.Commands;
using Doctorly.Application.DTOs;
using Doctorly.Application.Queries;
using Doctorly.Application.Services;
using Doctorly.Domain.Entities;
using Doctorly.Domain.Repositories;
using FluentAssertions;
using Moq;
using Xunit;

namespace Doctorly.Tests.UnitTests.Services
{
    public class EventServiceTests
    {
        private readonly Mock<ICalendarEventRepository> _eventRepositoryMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IQueueService> _queueServiceMock;
        private readonly EventService _sut;

        public EventServiceTests()
        {
            _eventRepositoryMock = new Mock<ICalendarEventRepository>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _queueServiceMock = new Mock<IQueueService>();
            _sut = new EventService(
                _eventRepositoryMock.Object,
                _userRepositoryMock.Object,
                _queueServiceMock.Object
            );
        }

        [Fact]
        public async Task CreateEventAsync_WithValidCommand_ShouldCreateEventAndQueueNotifications()
        {
            var organizerId = Guid.NewGuid();
            var attendeeId1 = Guid.NewGuid();
            var attendeeId2 = Guid.NewGuid();

            var organizer = new User("Organizer", "organizer@example.com", "+1111111111");
            typeof(User).GetProperty("Id").SetValue(organizer, organizerId);

            var attendee1 = new User("Attendee 1", "attendee1@example.com", "+2222222222");
            typeof(User).GetProperty("Id").SetValue(attendee1, attendeeId1);

            var attendee2 = new User("Attendee 2", "attendee2@example.com", "+3333333333");
            typeof(User).GetProperty("Id").SetValue(attendee2, attendeeId2);

            var command = new CreateEventCommand
            {
                Title = "Team Meeting",
                Description = "Weekly sync",
                Location = "Conference Room A",
                StartTime = DateTime.UtcNow.AddDays(1),
                EndTime = DateTime.UtcNow.AddDays(1).AddHours(1),
                OrganizerId = organizerId,
                AttendeeUserIds = new List<Guid> { attendeeId1, attendeeId2 }
            };

            _userRepositoryMock.Setup(x => x.GetByIdAsync(organizerId)).ReturnsAsync(organizer);
            _userRepositoryMock.Setup(x => x.ExistsAsync(organizerId)).ReturnsAsync(true);
            _userRepositoryMock.Setup(x => x.GetByIdAsync(attendeeId1)).ReturnsAsync(attendee1);
            _userRepositoryMock.Setup(x => x.ExistsAsync(attendeeId1)).ReturnsAsync(true);
            _userRepositoryMock.Setup(x => x.GetByIdAsync(attendeeId2)).ReturnsAsync(attendee2);
            _userRepositoryMock.Setup(x => x.ExistsAsync(attendeeId2)).ReturnsAsync(true);
            _eventRepositoryMock.Setup(x => x.AddAsync(It.IsAny<CalendarEvent>())).ReturnsAsync((CalendarEvent e) => e);
            _queueServiceMock.Setup(x => x.QueueBatchNotificationsAsync(It.IsAny<IEnumerable<NotificationMessageDto>>())).Returns(Task.CompletedTask);

            var result = await _sut.CreateEventAsync(command);

            result.Should().NotBeNull();
            result.Title.Should().Be(command.Title);
            result.Organizer.Should().NotBeNull();
            result.Organizer.Id.Should().Be(organizerId);
            result.Attendees.Should().HaveCount(2);

            _eventRepositoryMock.Verify(x => x.AddAsync(It.IsAny<CalendarEvent>()), Times.Once);
            _queueServiceMock.Verify(x => x.QueueBatchNotificationsAsync(
                It.Is<IEnumerable<NotificationMessageDto>>(notifications => notifications.Count() == 3)), 
                Times.Once);
        }

        [Fact]
        public async Task GetEventByIdAsync_WithExistingId_ShouldReturnEvent()
        {
            var eventId = Guid.NewGuid();
            var organizerId = Guid.NewGuid();
            var organizer = new User("Organizer", "organizer@example.com", "+1111111111");
            typeof(User).GetProperty("Id").SetValue(organizer, organizerId);

            var calendarEvent = new CalendarEvent(
                "Meeting",
                "Description",
                DateTime.UtcNow.AddDays(1),
                DateTime.UtcNow.AddDays(1).AddHours(1),
                organizerId,
                "Location"
            );
            typeof(CalendarEvent).GetProperty("Id").SetValue(calendarEvent, eventId);
            typeof(CalendarEvent).GetProperty("Organizer").SetValue(calendarEvent, organizer);

            _eventRepositoryMock.Setup(x => x.GetByIdAsync(eventId)).ReturnsAsync(calendarEvent);
            _userRepositoryMock.Setup(x => x.GetByIdAsync(organizerId)).ReturnsAsync(organizer);

            var query = new GetEventByIdQuery { Id = eventId };
            var result = await _sut.GetEventByIdAsync(query);

            result.Should().NotBeNull();
            result.Id.Should().Be(eventId);
            result.Title.Should().Be("Meeting");
        }

        [Fact]
        public async Task UpdateEventAsync_WithValidCommand_ShouldUpdateEventAndQueueNotifications()
        {
            var eventId = Guid.NewGuid();
            var organizerId = Guid.NewGuid();
            var organizer = new User("Organizer", "organizer@example.com", "+1111111111");
            typeof(User).GetProperty("Id").SetValue(organizer, organizerId);

            var calendarEvent = new CalendarEvent(
                "Old Title",
                "Old Description",
                DateTime.UtcNow.AddDays(1),
                DateTime.UtcNow.AddDays(1).AddHours(1),
                organizerId,
                "Old Location"
            );
            typeof(CalendarEvent).GetProperty("Id").SetValue(calendarEvent, eventId);
            typeof(CalendarEvent).GetProperty("Organizer").SetValue(calendarEvent, organizer);

            var command = new UpdateEventCommand
            {
                Id = eventId,
                Title = "New Title",
                Description = "New Description",
                Location = "New Location",
                StartTime = DateTime.UtcNow.AddDays(2),
                EndTime = DateTime.UtcNow.AddDays(2).AddHours(1),
                AttendeeUserIds = new List<Guid>()
            };

            _eventRepositoryMock.Setup(x => x.GetByIdAsync(eventId)).ReturnsAsync(calendarEvent);
            _userRepositoryMock.Setup(x => x.GetByIdAsync(organizerId)).ReturnsAsync(organizer);
            _eventRepositoryMock.Setup(x => x.UpdateAsync(It.IsAny<CalendarEvent>())).Returns(Task.CompletedTask);
            _queueServiceMock.Setup(x => x.QueueBatchNotificationsAsync(It.IsAny<IEnumerable<NotificationMessageDto>>())).Returns(Task.CompletedTask);

            var result = await _sut.UpdateEventAsync(command);

            result.Should().NotBeNull();
            result.Title.Should().Be("New Title");
            result.Description.Should().Be("New Description");

            _eventRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<CalendarEvent>()), Times.Once);
            _queueServiceMock.Verify(x => x.QueueBatchNotificationsAsync(It.IsAny<IEnumerable<NotificationMessageDto>>()), Times.Once);
        }

        [Fact]
        public async Task DeleteEventAsync_WithExistingId_ShouldDeleteEventAndQueueNotifications()
        {
            var eventId = Guid.NewGuid();
            var organizerId = Guid.NewGuid();
            var organizer = new User("Organizer", "organizer@example.com", "+1111111111");
            typeof(User).GetProperty("Id").SetValue(organizer, organizerId);

            var calendarEvent = new CalendarEvent(
                "Meeting",
                "Description",
                DateTime.UtcNow.AddDays(1),
                DateTime.UtcNow.AddDays(1).AddHours(1),
                organizerId,
                "Location"
            );
            typeof(CalendarEvent).GetProperty("Id").SetValue(calendarEvent, eventId);
            typeof(CalendarEvent).GetProperty("Organizer").SetValue(calendarEvent, organizer);

            var deleteCommand = new DeleteEventCommand { Id = eventId };

            _eventRepositoryMock.Setup(x => x.GetByIdAsync(eventId)).ReturnsAsync(calendarEvent);
            _userRepositoryMock.Setup(x => x.GetByIdAsync(organizerId)).ReturnsAsync(organizer);
            _eventRepositoryMock.Setup(x => x.UpdateAsync(It.IsAny<CalendarEvent>())).Returns(Task.CompletedTask);
            _queueServiceMock.Setup(x => x.QueueBatchNotificationsAsync(It.IsAny<IEnumerable<NotificationMessageDto>>())).Returns(Task.CompletedTask);

            await _sut.DeleteEventAsync(deleteCommand);

            _eventRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<CalendarEvent>()), Times.Once);
            _queueServiceMock.Verify(x => x.QueueBatchNotificationsAsync(It.IsAny<IEnumerable<NotificationMessageDto>>()), Times.Once);
        }

        [Fact]
        public async Task RespondToEventAsync_WithValidCommand_ShouldUpdateAttendeeStatusAndQueueNotification()
        {
            var eventId = Guid.NewGuid();
            var organizerId = Guid.NewGuid();
            var attendeeId = Guid.NewGuid();

            var organizer = new User("Organizer", "organizer@example.com", "+1111111111");
            typeof(User).GetProperty("Id").SetValue(organizer, organizerId);

            var attendee = new User("Attendee", "attendee@example.com", "+2222222222");
            typeof(User).GetProperty("Id").SetValue(attendee, attendeeId);

            var calendarEvent = new CalendarEvent(
                "Meeting",
                "Description",
                DateTime.UtcNow.AddDays(1),
                DateTime.UtcNow.AddDays(1).AddHours(1),
                organizerId,
                "Location"
            );
            typeof(CalendarEvent).GetProperty("Id").SetValue(calendarEvent, eventId);
            typeof(CalendarEvent).GetProperty("Organizer").SetValue(calendarEvent, organizer);
            calendarEvent.AddAttendee(attendeeId);

            var command = new RespondToEventCommand
            {
                EventId = eventId,
                UserId = attendeeId,
                Status = AttendanceStatus.Accepted
            };

            _eventRepositoryMock.Setup(x => x.GetByIdAsync(eventId)).ReturnsAsync(calendarEvent);
            _userRepositoryMock.Setup(x => x.GetByIdAsync(organizerId)).ReturnsAsync(organizer);
            _userRepositoryMock.Setup(x => x.GetByIdAsync(attendeeId)).ReturnsAsync(attendee);
            _eventRepositoryMock.Setup(x => x.UpdateAsync(It.IsAny<CalendarEvent>())).Returns(Task.CompletedTask);
            _queueServiceMock.Setup(x => x.QueueNotificationAsync(It.IsAny<NotificationMessageDto>())).Returns(Task.CompletedTask);

            await _sut.RespondToEventAsync(command);

            _eventRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<CalendarEvent>()), Times.Once);
            _queueServiceMock.Verify(x => x.QueueNotificationAsync(It.IsAny<NotificationMessageDto>()), Times.Once);
        }

        [Fact]
        public async Task GetAllEventsAsync_ShouldReturnAllEvents()
        {
            var organizerId = Guid.NewGuid();
            var organizer = new User("Organizer", "organizer@example.com", "+1111111111");
            typeof(User).GetProperty("Id").SetValue(organizer, organizerId);

            var event1 = new CalendarEvent("Event 1", "Desc", DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(1).AddHours(1), organizerId, "Loc");
            typeof(CalendarEvent).GetProperty("Organizer").SetValue(event1, organizer);

            var event2 = new CalendarEvent("Event 2", "Desc", DateTime.UtcNow.AddDays(3), DateTime.UtcNow.AddDays(3).AddHours(1), organizerId, "Loc");
            typeof(CalendarEvent).GetProperty("Organizer").SetValue(event2, organizer);

            var events = new List<CalendarEvent> { event1, event2 };

            _eventRepositoryMock.Setup(x => x.GetAllAsync()).ReturnsAsync(events);
            _userRepositoryMock.Setup(x => x.GetByIdAsync(organizerId)).ReturnsAsync(organizer);

            var query = new GetAllEventsQuery();
            var result = await _sut.GetAllEventsAsync(query);

            result.Should().HaveCount(2);
        }
    }
}
