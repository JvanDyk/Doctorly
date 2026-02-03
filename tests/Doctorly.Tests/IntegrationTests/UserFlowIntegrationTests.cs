using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Doctorly.Application.Commands;
using Doctorly.Application.DTOs;
using FluentAssertions;
using Xunit;

namespace Doctorly.Tests.IntegrationTests
{
    [Collection("Integration Tests")]
    public class UserFlowIntegrationTests
    {
        private readonly HttpClient _client;

        public UserFlowIntegrationTests(TestWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task CompleteUserFlow_CreateGetDelete_ShouldWorkEndToEnd()
        {
            var createCommand = new CreateUserCommand
            {
                FullName = "Test User",
                Email = "testuser@example.com",
                PhoneNumber = "+1234567890"
            };

            var createResponse = await _client.PostAsJsonAsync("/api/users", createCommand);
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            var createdUser = await createResponse.Content.ReadFromJsonAsync<UserDto>();
            createdUser.Should().NotBeNull();
            createdUser.FullName.Should().Be(createCommand.FullName);
            createdUser.Email.Should().Be(createCommand.Email);
            createdUser.Id.Should().NotBeEmpty();

            var getResponse = await _client.GetAsync($"/api/users/{createdUser.Id}");
            getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var retrievedUser = await getResponse.Content.ReadFromJsonAsync<UserDto>();
            retrievedUser.Id.Should().Be(createdUser.Id);
            retrievedUser.FullName.Should().Be(createdUser.FullName);

            var getByEmailResponse = await _client.GetAsync($"/api/users/email/{createdUser.Email}");
            getByEmailResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var userByEmail = await getByEmailResponse.Content.ReadFromJsonAsync<UserDto>();
            userByEmail.Id.Should().Be(createdUser.Id);

            var deleteResponse = await _client.DeleteAsync($"/api/users/{createdUser.Id}");
            deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

            var getDeletedResponse = await _client.GetAsync($"/api/users/{createdUser.Id}");
            getDeletedResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task GetAllUsers_ShouldReturnAllCreatedUsers()
        {
            var user1 = await CreateUserAsync("User One", "user1@test.com", "+1111111111");
            var user2 = await CreateUserAsync("User Two", "user2@test.com", "+2222222222");

            var response = await _client.GetAsync("/api/users");
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var users = await response.Content.ReadFromJsonAsync<List<UserDto>>();
            users.Should().Contain(u => u.Id == user1.Id);
            users.Should().Contain(u => u.Id == user2.Id);
        }

        [Fact]
        public async Task CreateUser_WithInvalidEmail_ShouldReturnBadRequest()
        {
            var createCommand = new CreateUserCommand
            {
                FullName = "Invalid User",
                Email = "not-an-email",
                PhoneNumber = "+1234567890"
            };

            var response = await _client.PostAsJsonAsync("/api/users", createCommand);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetUser_WithNonExistentId_ShouldReturnNotFound()
        {
            var nonExistentId = Guid.NewGuid();
            var response = await _client.GetAsync($"/api/users/{nonExistentId}");
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        private async Task<UserDto> CreateUserAsync(string name, string email, string phone)
        {
            var command = new CreateUserCommand { FullName = name, Email = email, PhoneNumber = phone };
            var response = await _client.PostAsJsonAsync("/api/users", command);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<UserDto>();
        }
    }
}
