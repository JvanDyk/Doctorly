using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Doctorly.Application.Commands;
using Doctorly.Domain.Entities.Queue;
using Doctorly.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Doctorly.Tests.IntegrationTests
{
    [Collection("Integration Tests")]
    public class QueueIntegrationTests
    {
        private readonly HttpClient _client;
        private readonly TestWebApplicationFactory _factory;

        public QueueIntegrationTests(TestWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task CreateEvent_ShouldAddNotificationsToQueue()
        {
            var organizerCommand = new CreateUserCommand
            {
                FullName = "Queue Test Organizer",
                Email = "queueorg@test.com",
                PhoneNumber = "+1234567890"
            };

            var organizerResponse = await _client.PostAsJsonAsync("/api/users", organizerCommand);
            organizerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
            var organizer = await organizerResponse.Content.ReadFromJsonAsync<UserDto>();

            var attendee1Command = new CreateUserCommand
            {
                FullName = "Queue Attendee 1",
                Email = "queueatt1@test.com",
                PhoneNumber = "+1111111111"
            };

            var attendee1Response = await _client.PostAsJsonAsync("/api/users", attendee1Command);
            var attendee1 = await attendee1Response.Content.ReadFromJsonAsync<UserDto>();

            var attendee2Command = new CreateUserCommand
            {
                FullName = "Queue Attendee 2",
                Email = "queueatt2@test.com",
                PhoneNumber = "+2222222222"
            };

            var attendee2Response = await _client.PostAsJsonAsync("/api/users", attendee2Command);
            var attendee2 = await attendee2Response.Content.ReadFromJsonAsync<UserDto>();

            var eventCommand = new CreateEventCommand
            {
                Title = "Queue Test Event",
                Description = "Testing queue notifications",
                Location = "Test Location",
                StartTime = DateTime.UtcNow.AddDays(1),
                EndTime = DateTime.UtcNow.AddDays(1).AddHours(1),
                OrganizerId = organizer.Id,
                AttendeeUserIds = new List<Guid> { attendee1.Id, attendee2.Id }
            };

            var eventResponse = await _client.PostAsJsonAsync("/api/events", eventCommand);
            eventResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            using (var scope = _factory.Services.CreateScope())
            {
                var queueDb = scope.ServiceProvider.GetRequiredService<QueueDbContext>();
                var queueMessages = queueDb.QueueMessages
                    .Where(m => m.Status == QueueStatus.Pending)
                    .ToList();

                queueMessages.Count.Should().BeGreaterThanOrEqualTo(3);

                var options = new System.Text.Json.JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true 
                };

                var recipients = queueMessages
                    .Select(m => 
                    {
                        var doc = System.Text.Json.JsonDocument.Parse(m.Payload);
                        var root = doc.RootElement;
                        return root.TryGetProperty("RecipientEmail", out var email) ? email.GetString() :
                               root.TryGetProperty("recipientEmail", out var email2) ? email2.GetString() : null;
                    })
                    .Where(e => e != null)
                    .ToList();

                recipients.Should().Contain(organizer.Email);
                recipients.Should().Contain(attendee1.Email);
                recipients.Should().Contain(attendee2.Email);
            }

            var statsResponse = await _client.GetAsync("/api/queue/statistics");
            statsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var stats = await statsResponse.Content.ReadFromJsonAsync<QueueStatisticsDto>();
            stats.PendingCount.Should().BeGreaterThanOrEqualTo(3);

            var pendingResponse = await _client.GetAsync("/api/queue/pending?limit=20");
            pendingResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var pendingMessages = await pendingResponse.Content.ReadFromJsonAsync<List<QueueMessageDto>>();
            pendingMessages.Count.Should().BeGreaterThanOrEqualTo(3);
        }

        public class UserDto
        {
            public Guid Id { get; set; }
            public string FullName { get; set; }
            public string Email { get; set; }
            public string PhoneNumber { get; set; }
        }

        public class QueueStatisticsDto
        {
            public int PendingCount { get; set; }
            public int ProcessingCount { get; set; }
            public int CompletedCount { get; set; }
            public int FailedCount { get; set; }
        }

        public class QueueMessageDto
        {
            public Guid Id { get; set; }
            public string MessageType { get; set; }
            public string Payload { get; set; }
            public int Status { get; set; }
        }
    }
}
