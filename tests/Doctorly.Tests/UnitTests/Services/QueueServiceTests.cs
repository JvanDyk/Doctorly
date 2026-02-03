using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Doctorly.Application.DTOs;
using Doctorly.Domain.Entities.Queue;
using Doctorly.Domain.Repositories;
using Doctorly.Infrastructure.Services;
using FluentAssertions;
using Moq;
using Xunit;

namespace Doctorly.Tests.UnitTests.Services
{
    public class QueueServiceTests
    {
        private readonly Mock<IQueueRepository> _queueRepositoryMock;
        private readonly QueueService _sut;

        public QueueServiceTests()
        {
            _queueRepositoryMock = new Mock<IQueueRepository>();
            _sut = new QueueService(_queueRepositoryMock.Object);
        }

        [Fact]
        public async Task EnqueueNotificationAsync_ShouldSerializeAndEnqueueMessage()
        {
            var notification = new NotificationMessageDto
            {
                EventId = Guid.NewGuid(),
                EventTitle = "Team Meeting",
                RecipientEmail = "user@example.com",
                RecipientName = "John Doe",
                NotificationType = "EventCreated"
            };

            QueueMessage capturedMessage = null;
            _queueRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<QueueMessage>()))
                .Callback<QueueMessage>(msg => capturedMessage = msg)
                .ReturnsAsync((QueueMessage m) => m);

            await _sut.QueueNotificationAsync(notification);

            _queueRepositoryMock.Verify(x => x.AddAsync(It.IsAny<QueueMessage>()), Times.Once);

            capturedMessage.Should().NotBeNull();
            capturedMessage.MessageType.Should().Be("EmailNotification");
            capturedMessage.Status.Should().Be(QueueStatus.Pending);
            capturedMessage.RetryCount.Should().Be(0);
            capturedMessage.MaxRetries.Should().Be(3);

            var deserializedPayload = JsonSerializer.Deserialize<NotificationMessageDto>(capturedMessage.Payload);
            deserializedPayload.Should().NotBeNull();
            deserializedPayload.EventId.Should().Be(notification.EventId);
            deserializedPayload.EventTitle.Should().Be(notification.EventTitle);
            deserializedPayload.RecipientEmail.Should().Be(notification.RecipientEmail);
        }

        [Fact]
        public async Task EnqueueNotificationAsync_ShouldHandleNullRecipientName()
        {
            var notification = new NotificationMessageDto
            {
                EventId = Guid.NewGuid(),
                EventTitle = "Meeting",
                RecipientEmail = "test@example.com",
                RecipientName = null,
                NotificationType = "EventUpdated"
            };

            await _sut.QueueNotificationAsync(notification);

            _queueRepositoryMock.Verify(x => x.AddAsync(It.Is<QueueMessage>(
                msg => !string.IsNullOrEmpty(msg.Payload)
            )), Times.Once);
        }

        [Fact]
        public async Task QueueNotificationAsync_ShouldSetCorrectTimestamps()
        {
            var notification = new NotificationMessageDto
            {
                EventId = Guid.NewGuid(),
                EventTitle = "Test Event",
                RecipientEmail = "test@example.com",
                RecipientName = "Test User",
                NotificationType = "Test"
            };

            var beforeEnqueue = DateTime.UtcNow;
            QueueMessage capturedMessage = null;

            _queueRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<QueueMessage>()))
                .Callback<QueueMessage>(msg => capturedMessage = msg)
                .ReturnsAsync((QueueMessage m) => m);

            await _sut.QueueNotificationAsync(notification);

            var afterEnqueue = DateTime.UtcNow;

            capturedMessage.CreatedAt.Should().BeOnOrAfter(beforeEnqueue);
            capturedMessage.CreatedAt.Should().BeOnOrBefore(afterEnqueue);
            capturedMessage.UpdatedAt.Should().BeOnOrAfter(beforeEnqueue);
            capturedMessage.UpdatedAt.Should().BeOnOrBefore(afterEnqueue);
        }

        [Fact]
        public async Task QueueBatchNotificationsAsync_ShouldEnqueueMultipleNotifications()
        {
            var notifications = new List<NotificationMessageDto>
            {
                new NotificationMessageDto
                {
                    EventId = Guid.NewGuid(),
                    EventTitle = "Team Meeting",
                    RecipientEmail = "user1@example.com",
                    RecipientName = "User One",
                    NotificationType = "EventCreated"
                },
                new NotificationMessageDto
                {
                    EventId = Guid.NewGuid(),
                    EventTitle = "Team Meeting",
                    RecipientEmail = "user2@example.com",
                    RecipientName = "User Two",
                    NotificationType = "EventCreated"
                },
                new NotificationMessageDto
                {
                    EventId = Guid.NewGuid(),
                    EventTitle = "Team Meeting",
                    RecipientEmail = "user3@example.com",
                    RecipientName = "User Three",
                    NotificationType = "EventCreated"
                }
            };

            var capturedMessages = new List<QueueMessage>();
            _queueRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<QueueMessage>()))
                .Callback<QueueMessage>(msg => capturedMessages.Add(msg))
                .ReturnsAsync((QueueMessage m) => m);

            await _sut.QueueBatchNotificationsAsync(notifications);

            _queueRepositoryMock.Verify(x => x.AddAsync(It.IsAny<QueueMessage>()), Times.Exactly(3));
            capturedMessages.Should().HaveCount(3);

            for (int i = 0; i < 3; i++)
            {
                capturedMessages[i].MessageType.Should().Be("EmailNotification");
                capturedMessages[i].Status.Should().Be(QueueStatus.Pending);
                capturedMessages[i].MaxRetries.Should().Be(3);

                var deserializedPayload = JsonSerializer.Deserialize<NotificationMessageDto>(capturedMessages[i].Payload);
                deserializedPayload.RecipientEmail.Should().Be(notifications[i].RecipientEmail);
                deserializedPayload.RecipientName.Should().Be(notifications[i].RecipientName);
            }
        }

        [Fact]
        public async Task QueueBatchNotificationsAsync_WithEmptyList_ShouldNotEnqueueAnything()
        {
            var notifications = new List<NotificationMessageDto>();

            await _sut.QueueBatchNotificationsAsync(notifications);

            _queueRepositoryMock.Verify(x => x.AddAsync(It.IsAny<QueueMessage>()), Times.Never);
        }

        [Fact]
        public async Task QueueBatchNotificationsAsync_WithNull_ShouldNotEnqueueAnything()
        {
            await _sut.QueueBatchNotificationsAsync(null);

            _queueRepositoryMock.Verify(x => x.AddAsync(It.IsAny<QueueMessage>()), Times.Never);
        }

        [Fact]
        public async Task QueueBatchNotificationsAsync_ShouldHandleSingleNotification()
        {
            var notifications = new List<NotificationMessageDto>
            {
                new NotificationMessageDto
                {
                    EventId = Guid.NewGuid(),
                    EventTitle = "Solo Event",
                    RecipientEmail = "solo@example.com",
                    RecipientName = "Solo User",
                    NotificationType = "EventUpdated"
                }
            };

            await _sut.QueueBatchNotificationsAsync(notifications);

            _queueRepositoryMock.Verify(x => x.AddAsync(It.IsAny<QueueMessage>()), Times.Once);
        }

        [Fact]
        public async Task QueueBatchNotificationsAsync_ShouldHandleLargeBatch()
        {
            var notifications = Enumerable.Range(1, 50).Select(i => new NotificationMessageDto
            {
                EventId = Guid.NewGuid(),
                EventTitle = "Large Event",
                RecipientEmail = $"user{i}@example.com",
                RecipientName = $"User {i}",
                NotificationType = "EventCreated"
            }).ToList();

            await _sut.QueueBatchNotificationsAsync(notifications);

            _queueRepositoryMock.Verify(x => x.AddAsync(It.IsAny<QueueMessage>()), Times.Exactly(50));
        }

        [Fact]
        public async Task QueueBatchNotificationsAsync_ShouldSerializeEachNotificationCorrectly()
        {
            var eventId = Guid.NewGuid();
            var notifications = new List<NotificationMessageDto>
            {
                new NotificationMessageDto
                {
                    EventId = eventId,
                    EventTitle = "Important Meeting",
                    RecipientEmail = "organizer@example.com",
                    RecipientName = "Organizer",
                    NotificationType = "EventCreated",
                    EventStartTime = DateTime.UtcNow.AddDays(1),
                    EventEndTime = DateTime.UtcNow.AddDays(1).AddHours(2),
                    Location = "Conference Room A",
                    OrganizerName = "Organizer",
                    OrganizerEmail = "organizer@example.com"
                },
                new NotificationMessageDto
                {
                    EventId = eventId,
                    EventTitle = "Important Meeting",
                    RecipientEmail = "attendee@example.com",
                    RecipientName = "Attendee",
                    NotificationType = "EventCreated",
                    EventStartTime = DateTime.UtcNow.AddDays(1),
                    EventEndTime = DateTime.UtcNow.AddDays(1).AddHours(2),
                    Location = "Conference Room A",
                    OrganizerName = "Organizer",
                    OrganizerEmail = "organizer@example.com"
                }
            };

            var capturedMessages = new List<QueueMessage>();
            _queueRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<QueueMessage>()))
                .Callback<QueueMessage>(msg => capturedMessages.Add(msg))
                .ReturnsAsync((QueueMessage m) => m);

            await _sut.QueueBatchNotificationsAsync(notifications);

            capturedMessages.Should().HaveCount(2);

            var organizerPayload = JsonSerializer.Deserialize<NotificationMessageDto>(capturedMessages[0].Payload);
            organizerPayload.EventId.Should().Be(eventId);
            organizerPayload.RecipientEmail.Should().Be("organizer@example.com");
            organizerPayload.Location.Should().Be("Conference Room A");

            var attendeePayload = JsonSerializer.Deserialize<NotificationMessageDto>(capturedMessages[1].Payload);
            attendeePayload.EventId.Should().Be(eventId);
            attendeePayload.RecipientEmail.Should().Be("attendee@example.com");
            attendeePayload.Location.Should().Be("Conference Room A");
        }
    }
}
