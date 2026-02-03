using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Doctorly.Application.Commands;
using Doctorly.Application.Services;
using Doctorly.Domain.Entities;
using Doctorly.Domain.Repositories;
using FluentAssertions;
using Moq;
using Xunit;

namespace Doctorly.Tests.UnitTests.Services
{
    public class UserServiceTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly UserService _sut;

        public UserServiceTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _sut = new UserService(_userRepositoryMock.Object);
        }

        [Fact]
        public async Task CreateUserAsync_WithValidCommand_ShouldCreateUser()
        {
            var command = new CreateUserCommand
            {
                FullName = "John Doe",
                Email = "john.doe@example.com",
                PhoneNumber = "+1234567890"
            };

            _userRepositoryMock
                .Setup(x => x.AddAsync(It.IsAny<User>()))
                .ReturnsAsync((User u) => u);

            var result = await _sut.CreateUserAsync(command);

            result.Should().NotBeNull();
            result.FullName.Should().Be(command.FullName);
            result.Email.Should().Be(command.Email);
            result.PhoneNumber.Should().Be(command.PhoneNumber);
            result.Id.Should().NotBeEmpty();

            _userRepositoryMock.Verify(x => x.AddAsync(It.Is<User>(u =>
                u.FullName == command.FullName &&
                u.Email == command.Email &&
                u.PhoneNumber == command.PhoneNumber
            )), Times.Once);
        }

        [Fact]
        public async Task GetUserByIdAsync_WithExistingId_ShouldReturnUser()
        {
            var userId = Guid.NewGuid();
            var user = new User("John Doe", "john.doe@example.com", "+1234567890");
            typeof(User).GetProperty("Id").SetValue(user, userId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId))
                .ReturnsAsync(user);

            var result = await _sut.GetUserByIdAsync(userId);

            result.Should().NotBeNull();
            result.Id.Should().Be(userId);
            result.FullName.Should().Be(user.FullName);
            result.Email.Should().Be(user.Email);
        }

        [Fact]
        public async Task GetUserByIdAsync_WithNonExistingId_ShouldThrowException()
        {
            var userId = Guid.NewGuid();
            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId))
                .ReturnsAsync((User)null);

            Func<Task> act = async () => await _sut.GetUserByIdAsync(userId);

            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task GetUserByEmailAsync_WithExistingEmail_ShouldReturnUser()
        {
            var email = "john.doe@example.com";
            var user = new User("John Doe", email, "+1234567890");

            _userRepositoryMock
                .Setup(x => x.GetByEmailAsync(email))
                .ReturnsAsync(user);

            var result = await _sut.GetUserByEmailAsync(email);

            result.Should().NotBeNull();
            result.Email.Should().Be(email);
        }

        [Fact]
        public async Task GetAllUsersAsync_ShouldReturnAllUsers()
        {
            var users = new List<User>
            {
                new User("John Doe", "john@example.com", "+1234567890"),
                new User("Jane Smith", "jane@example.com", "+0987654321")
            };

            _userRepositoryMock
                .Setup(x => x.GetAllAsync())
                .ReturnsAsync(users);

            var result = await _sut.GetAllUsersAsync();

            result.Should().HaveCount(2);
            result.Should().Contain(u => u.FullName == "John Doe");
            result.Should().Contain(u => u.FullName == "Jane Smith");
        }

        [Fact]
        public async Task DeleteUserAsync_WithExistingId_ShouldDeleteUser()
        {
            var userId = Guid.NewGuid();

            _userRepositoryMock
                .Setup(x => x.ExistsAsync(userId))
                .ReturnsAsync(true);
            _userRepositoryMock
                .Setup(x => x.DeleteAsync(userId))
                .Returns(Task.CompletedTask);

            await _sut.DeleteUserAsync(userId);

            _userRepositoryMock.Verify(x => x.DeleteAsync(userId), Times.Once);
        }
    }
}
