using FluentAssertions;
using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Enums;
using ManuPlan.IAM.Models;
using ManuPlan.IAM.Repository.Interfaces;
using ManuPlan.IAM.Services;
using ManuPlan.IAM.Services.Implementation;
using ManuPlan.IAM.Helpers;

using Moq;

namespace ManuPlan.IAMM.Tests
{
    public class UserServiceTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IAuditLogService> _auditLogServiceMock;
        private readonly UserService _userService;

        public UserServiceTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _auditLogServiceMock = new Mock<IAuditLogService>();
            _userService = new UserService(
                _userRepositoryMock.Object,
                _auditLogServiceMock.Object
            );
        }

        [Fact]
        public async Task AddUserAsync_ValidUser_ShouldAddSuccessfully()
        {
            // Arrange
            var dto = new CreateUserDto
            {
                Name = "Ali Admin",
                Email = "ali@manuplan.com",
                Password = "Admin@12345",
                Role = UserRoles.Admin
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User>());

            _userRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<User>()))
                .Returns(Task.CompletedTask);

            _auditLogServiceMock
                .Setup(a => a.AddAsync(It.IsAny<CreateAuditLogDto>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _userService.AddUserAsync(dto);

            // Assert
            await act.Should().NotThrowAsync();
            _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
        }

        [Fact]
        public async Task AddUserAsync_DuplicateEmail_ShouldThrowException()
        {
            // Arrange
            var dto = new CreateUserDto
            {
                Name = "Ali Admin",
                Email = "ali@manuplan.com",
                Password = "Admin@12345",
                Role = UserRoles.Admin
            };

            var existingUsers = new List<User>
            {
                new User { Email = "ali@manuplan.com" }
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(existingUsers);

            // Act
            var act = async () => await _userService.AddUserAsync(dto);

            // Assert
            await act.Should().ThrowAsync<ConflictException>()
                .WithMessage("Email already exists!");  // ← FIXED: exact message
        }

        [Fact]
        public async Task GetUserByIdAsync_ValidId_ShouldReturnUser()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var user = new User
            {
                UserId = userId,
                Name = "Ali Admin",
                Email = "ali@manuplan.com",
                Role = UserRoles.Admin,
                Status = UserStatus.Active
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(user);

            // Act
            var result = await _userService.GetUserByIdAsync(userId);

            // Assert
            result.Should().NotBeNull();
            result.UserId.Should().Be(userId);
            result.Name.Should().Be("Ali Admin");
        }

        [Fact]
        public async Task GetUserByIdAsync_InvalidId_ShouldThrowNotFoundException()  // ← FIXED: name
        {
            // Arrange
            var userId = Guid.NewGuid();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync((User?)null);

            // Act
            var act = async () => await _userService.GetUserByIdAsync(userId);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>()
                .WithMessage("User not found!");
        }

        [Fact]
        public async Task UpdateUserAsync_ValidId_ShouldUpdateSuccessfully()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var dto = new CreateUserDto
            {
                Name = "Ali Updated",
                Email = "ali@manuplan.com",
                Password = "Admin@12345",
                Role = UserRoles.Admin
            };

            var existingUser = new User
            {
                UserId = userId,
                Name = "Ali Admin",
                Email = "ali@manuplan.com",
                Role = UserRoles.Admin,
                Status = UserStatus.Active
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(existingUser);

            _userRepositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<User>()))
                .Returns(Task.CompletedTask);

            _auditLogServiceMock
                .Setup(a => a.AddAsync(It.IsAny<CreateAuditLogDto>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _userService.UpdateUserAsync(userId, dto);

            // Assert
            await act.Should().NotThrowAsync();
            _userRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<User>()), Times.Once);
        }

        [Fact]
        public async Task UpdateUserAsync_InvalidId_ShouldThrowException()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var dto = new CreateUserDto
            {
                Name = "Ali Updated",
                Email = "ali@manuplan.com",
                Password = "Admin@12345",
                Role = UserRoles.Admin
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync((User?)null);

            // Act
            var act = async () => await _userService.UpdateUserAsync(userId, dto);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>()
                .WithMessage("User not found!");
        }

        [Fact]
        public async Task DeleteUserAsync_ValidId_ShouldDeleteSuccessfully()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var existingUser = new User
            {
                UserId = userId,
                Name = "Ali Admin",
                Status = UserStatus.Active
            };

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(existingUser);

            _userRepositoryMock
                .Setup(r => r.DeleteAsync(userId))
                .Returns(Task.CompletedTask);

            _auditLogServiceMock
                .Setup(a => a.AddAsync(It.IsAny<CreateAuditLogDto>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _userService.DeleteUserAsync(userId);

            // Assert
            await act.Should().NotThrowAsync();
            _userRepositoryMock.Verify(r => r.DeleteAsync(userId), Times.Once);
        }

        [Fact]
        public async Task DeleteUserAsync_InvalidId_ShouldThrowException()
        {
            // Arrange
            var userId = Guid.NewGuid();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync((User?)null);

            // Act
            var act = async () => await _userService.DeleteUserAsync(userId);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>()
                .WithMessage("User not found!");
        }

        [Fact]
        public async Task GetAllUsersAsync_ShouldReturnAllUsers()
        {
            // Arrange
            var users = new List<User>
            {
                new User { UserId = Guid.NewGuid(), Name = "Ali", Email = "ali@manuplan.com", Role = UserRoles.Admin, Status = UserStatus.Active },
                new User { UserId = Guid.NewGuid(), Name = "Sara", Email = "sara@manuplan.com", Role = UserRoles.Planner, Status = UserStatus.Active }
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(users);

            // Act
            var result = await _userService.GetAllUsersAsync();

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(2);
        }
    }
}