using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Doctorly.Application.Commands;
using Doctorly.Application.DTOs;
using Doctorly.Domain.Entities;
using Doctorly.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Doctorly.Tests.IntegrationTests
{
    [Collection("Integration Tests")]
    public class EventFlowIntegrationTests
    {
        private readonly HttpClient _client;
        private readonly TestWebApplicationFactory _factory;

        public EventFlowIntegrationTests(TestWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task CompleteEventFlow_CreateUpdateRespondDelete_ShouldWorkEndToEnd()
        {
            var organizer = await CreateUserAsync("Organizer", "organizer@test.com", "+1111111111");
            var attendee1 = await CreateUserAsync("Attendee 1", "attendee1@test.com", "+2222222222");
            var attendee2 = await CreateUserAsync("Attendee 2", "attendee2@test.com", "+3333333333");

            var createCommand = new CreateEventCommand
            {
                Title = "Integration Test Meeting",
                Description = "Testing the complete flow",
                Location = "Test Room",
                StartTime = DateTime.UtcNow.AddDays(1),
                EndTime = DateTime.UtcNow.AddDays(1).AddHours(2),
                OrganizerId = organizer.Id,
                AttendeeUserIds = new List<Guid> { attendee1.Id, attendee2.Id }
            };

            var createResponse = await _client.PostAsJsonAsync("/api/events", createCommand);
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            var createdEvent = await createResponse.Content.ReadFromJsonAsync<CalendarEventDto>();
            createdEvent.Should().NotBeNull();
            createdEvent.Title.Should().Be(createCommand.Title);
            createdEvent.Attendees.Should().HaveCount(2);
            createdEvent.Organizer.Id.Should().Be(organizer.Id);

            await VerifyQueueMessagesCreated(3);

            var getResponse = await _client.GetAsync($"/api/events/{createdEvent.Id}");
            getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var retrievedEvent = await getResponse.Content.ReadFromJsonAsync<CalendarEventDto>();
            retrievedEvent.Id.Should().Be(createdEvent.Id);

            var updateCommand = new UpdateEventCommand
            {
                Id = createdEvent.Id,
                Title = "Updated Meeting Title",
                Description = "Updated description",
                Location = "Updated Location",
                StartTime = createCommand.StartTime,
                EndTime = createCommand.EndTime,
                AttendeeUserIds = new List<Guid> { attendee1.Id }
            };

            var updateResponse = await _client.PutAsJsonAsync($"/api/events/{createdEvent.Id}", updateCommand);
            updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var updatedEvent = await updateResponse.Content.ReadFromJsonAsync<CalendarEventDto>();
            updatedEvent.Title.Should().Be("Updated Meeting Title");
            updatedEvent.Attendees.Should().HaveCount(1);

            var respondCommand = new RespondToEventCommand
            {
                EventId = createdEvent.Id,
                UserId = attendee1.Id,
                Status = AttendanceStatus.Accepted
            };

            var respondResponse = await _client.PostAsJsonAsync($"/api/events/{createdEvent.Id}/respond", respondCommand);
            respondResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var eventAfterResponse = await _client.GetAsync($"/api/events/{createdEvent.Id}");
            var eventDto = await eventAfterResponse.Content.ReadFromJsonAsync<CalendarEventDto>();
            var attendeeStatus = eventDto.Attendees.First(a => a.UserId == attendee1.Id);
            attendeeStatus.Status.Should().Be((int)AttendanceStatus.Accepted);

            var deleteResponse = await _client.DeleteAsync($"/api/events/{createdEvent.Id}");
            deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

            var getDeletedResponse = await _client.GetAsync($"/api/events/{createdEvent.Id}");
            getDeletedResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            await VerifyQueueMessagesExist();
        }

        [Fact]
        public async Task SearchEvents_WithMultipleEvents_ShouldReturnFilteredResults()
        {
            var organizer = await CreateUserAsync("Search Organizer", "search@test.com", "+9999999999");

            var event1 = await CreateEventAsync("Team Standup", "Daily sync", organizer.Id);
            var event2 = await CreateEventAsync("Project Review", "Weekly review", organizer.Id);
            var event3 = await CreateEventAsync("Team Building", "Monthly event", organizer.Id);

            var searchResponse = await _client.GetAsync("/api/events/search?searchTerm=team");
            searchResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var results = await searchResponse.Content.ReadFromJsonAsync<List<CalendarEventDto>>();
            results.Should().HaveCountGreaterThanOrEqualTo(2);
            results.Should().Contain(e => e.Title.Contains("Team"));
        }

        [Fact]
        public async Task GetEventsByDateRange_ShouldFilterCorrectly()
        {
            var organizer = await CreateUserAsync("Date Organizer", "date@test.com", "+8888888888");

            var startDate = DateTime.UtcNow.Date.AddDays(5);
            var endDate = startDate.AddDays(10);

            var eventInRange = await CreateEventWithDateAsync("Event In Range", organizer.Id, startDate.AddDays(3));
            var eventOutOfRange = await CreateEventWithDateAsync("Event Out Of Range", organizer.Id, endDate.AddDays(5));

            var response = await _client.GetAsync($"/api/events?startDate={startDate:O}&endDate={endDate:O}");
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var events = await response.Content.ReadFromJsonAsync<List<CalendarEventDto>>();
            events.Should().Contain(e => e.Id == eventInRange.Id);
            events.Should().NotContain(e => e.Id == eventOutOfRange.Id);
        }

        private async Task<UserDto> CreateUserAsync(string name, string email, string phone)
        {
            var command = new CreateUserCommand { FullName = name, Email = email, PhoneNumber = phone };
            var response = await _client.PostAsJsonAsync("/api/users", command);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<UserDto>();
        }

        private async Task<CalendarEventDto> CreateEventAsync(string title, string description, Guid organizerId)
        {
            var command = new CreateEventCommand
            {
                Title = title,
                Description = description,
                Location = "Test Location",
                StartTime = DateTime.UtcNow.AddDays(7),
                EndTime = DateTime.UtcNow.AddDays(7).AddHours(1),
                OrganizerId = organizerId,
                AttendeeUserIds = new List<Guid>()
            };

            var response = await _client.PostAsJsonAsync("/api/events", command);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<CalendarEventDto>();
        }

        private async Task<CalendarEventDto> CreateEventWithDateAsync(string title, Guid organizerId, DateTime startDate)
        {
            var command = new CreateEventCommand
            {
                Title = title,
                Description = "Test",
                Location = "Location",
                StartTime = startDate,
                EndTime = startDate.AddHours(1),
                OrganizerId = organizerId,
                AttendeeUserIds = new List<Guid>()
            };

            var response = await _client.PostAsJsonAsync("/api/events", command);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<CalendarEventDto>();
        }

        private async Task VerifyQueueMessagesCreated(int expectedMinimumCount)
        {
            using var scope = _factory.Services.CreateScope();
            var queueDb = scope.ServiceProvider.GetRequiredService<QueueDbContext>();

            var messages = await queueDb.QueueMessages.ToListAsync();
            messages.Should().HaveCountGreaterThanOrEqualTo(expectedMinimumCount);
        }

        private async Task VerifyQueueMessagesExist()
        {
            using var scope = _factory.Services.CreateScope();
            var queueDb = scope.ServiceProvider.GetRequiredService<QueueDbContext>();

            var messages = await queueDb.QueueMessages.ToListAsync();
            messages.Should().NotBeEmpty();
        }
    }
}
