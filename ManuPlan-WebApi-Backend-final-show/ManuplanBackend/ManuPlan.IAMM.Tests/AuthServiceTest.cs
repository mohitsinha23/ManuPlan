using FluentAssertions;
using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Enums;
using ManuPlan.IAM.Helpers;
using ManuPlan.IAM.Models;
using ManuPlan.IAM.Repository.Interfaces;
using ManuPlan.IAM.Services;
using ManuPlan.IAM.Services.Implementation;
using ManuPlan.IAM.Services.Interface;
using Microsoft.Extensions.Logging;
using Moq;

namespace ManuPlan.IAMM.Tests
{
    public class AuthServiceTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IJwtService> _jwtServiceMock;
        private readonly Mock<IAuditLogService> _auditLogServiceMock;
        private readonly Mock<IOtpStore> _otpStoreMock;
        private readonly Mock<ILogger<AuthService>> _loggerMock;
        private readonly AuthService _authService;

        public AuthServiceTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _jwtServiceMock = new Mock<IJwtService>();
            _auditLogServiceMock = new Mock<IAuditLogService>();
            _otpStoreMock = new Mock<IOtpStore>();
            _loggerMock = new Mock<ILogger<AuthService>>();

            _authService = new AuthService(
                _userRepositoryMock.Object,
                _jwtServiceMock.Object,
                _auditLogServiceMock.Object,
                _otpStoreMock.Object,
                _loggerMock.Object
            );
        }

        [Fact]
        public async Task LoginAsync_ValidCredentials_ShouldReturnOtpSent()
        {
            // Arrange — login is the FIRST factor: on success it sends an OTP
            // (the JWT is issued later in VerifyOtpAsync), so it returns "OTP_SENT".
            var dto = new LoginDto
            {
                Email = "ali@manuplan.com",
                Password = "Admin@12345"
            };

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Email = "ali@manuplan.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@12345"),
                Status = UserStatus.Active,
                Role = UserRoles.Admin
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User> { user });

            // Act
            var result = await _authService.LoginAsync(dto);

            // Assert
            result.Should().Be("OTP_SENT");
        }

        [Fact]
        public async Task LoginAsync_WrongPassword_ShouldThrowUnauthorized()
        {
            // Arrange
            var dto = new LoginDto
            {
                Email = "ali@manuplan.com",
                Password = "WrongPassword@123"
            };

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Email = "ali@manuplan.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@12345"),
                Status = UserStatus.Active
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User> { user });

            // Act
            var act = async () => await _authService.LoginAsync(dto);

            // Assert
            await act.Should().ThrowAsync<UnauthorizedException>()
                .WithMessage("Invalid email or password!");
        }

        [Fact]
        public async Task LoginAsync_UserNotFound_ShouldThrowUnauthorized()
        {
            // Arrange
            var dto = new LoginDto
            {
                Email = "notexist@manuplan.com",
                Password = "Admin@12345"
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User>());

            // Act
            var act = async () => await _authService.LoginAsync(dto);

            // Assert
            await act.Should().ThrowAsync<UnauthorizedException>()
                .WithMessage("Invalid email or password!");
        }

        [Fact]
        public async Task LoginAsync_InactiveUser_ShouldThrowUnauthorized()
        {
            // Arrange
            var dto = new LoginDto
            {
                Email = "ali@manuplan.com",
                Password = "Admin@12345"
            };

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Email = "ali@manuplan.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@12345"),
                Status = UserStatus.Inactive
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User> { user });

            // Act
            var act = async () => await _authService.LoginAsync(dto);

            // Assert
            await act.Should().ThrowAsync<UnauthorizedException>()
                .WithMessage("User account is inactive!");
        }

        [Fact]
        public async Task LoginAsync_SuspendedUser_ShouldThrowUnauthorized()
        {
            // Arrange
            var dto = new LoginDto
            {
                Email = "ali@manuplan.com",
                Password = "Admin@12345"
            };

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Email = "ali@manuplan.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@12345"),
                Status = UserStatus.Suspended
            };

            _userRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<User> { user });

            // Act
            var act = async () => await _authService.LoginAsync(dto);

            // Assert
            await act.Should().ThrowAsync<UnauthorizedException>()
                .WithMessage("User account is Suspended!");
        }
    }
}
