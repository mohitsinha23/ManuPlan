using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Enums;
using ManuPlan.IAM.Repository.Interfaces;
using ManuPlan.IAM.Services.Interface;
using ManuPlan.IAM.Helpers;

namespace ManuPlan.IAM.Services.Implementation
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository  _userRepository;
        private readonly IJwtService      _jwtService;
        private readonly IAuditLogService _auditLogService;
        private readonly IOtpStore        _otpStore;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            IUserRepository   userRepository,
            IJwtService       jwtService,
            IAuditLogService  auditLogService,
            IOtpStore         otpStore,
            ILogger<AuthService> logger)
        {
            _userRepository  = userRepository;
            _jwtService      = jwtService;
            _auditLogService = auditLogService;
            _otpStore        = otpStore;
            _logger          = logger;
        }

        public async Task<string> LoginAsync(LoginDto dto)
        {
            
            var allUsers = await _userRepository.GetAllAsync();
            var user = allUsers.FirstOrDefault(u => u.Email == dto.Email);

            if (user == null)
                throw new UnauthorizedException(ErrorMessages.InvalidCredentials);

            
            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
            if (!isPasswordValid)
                throw new UnauthorizedException(ErrorMessages.InvalidCredentials);

            
            if (user.Status == UserStatus.Inactive)
                throw new UnauthorizedException(ErrorMessages.AccountInactive);

            if (user.Status == UserStatus.Suspended)
                throw new UnauthorizedException(ErrorMessages.AccountSuspended);


            var otp = new Random().Next(100000, 999999).ToString();

            _otpStore.Save(dto.Email, new OtpEntry
            {
                Otp = otp,
                UserId = user.UserId,
                Email = user.Email,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5)
            });

            _logger.LogInformation("[MFA] OTP for {Email}: {Otp}", user.Email, otp);

            return "OTP_SENT";
        }

        public async Task LogoutAsync(Guid userId)
        {
            await _auditLogService.AddAsync(new CreateAuditLogDto
            {
                UserId = userId,
                Action = AuditActions.Logout,
                ResourceType = ResourceType.User,
                ResourceID = userId.ToString(),
                DetailsJSON = $"User {userId} logged out"
            });
        }

        public async Task<string> VerifyOtpAsync(VerifyOtpDto dto)
        {
            var entry = _otpStore.Get(dto.Email);

            if (entry == null)
                throw new UnauthorizedException(ErrorMessages.OtpNotFound);

            if (DateTime.UtcNow > entry.ExpiresAt)
            {
                _otpStore.Remove(dto.Email);
                throw new UnauthorizedException(ErrorMessages.OtpExpired);
            }

            if (entry.Otp != dto.Otp)
                throw new UnauthorizedException(ErrorMessages.OtpInvalid);

            
            _otpStore.Remove(dto.Email);

            var user = await _userRepository.GetByIdAsync(entry.UserId);
            var token = _jwtService.GenerateToken(user);

           
            await _auditLogService.AddAsync(new CreateAuditLogDto
            {
                UserId = user.UserId,
                Action = AuditActions.Login,
                ResourceType = ResourceType.User,
                ResourceID = user.UserId.ToString(),
                DetailsJSON = $"User {user.Email} logged in via MFA"
            });

            return token;
        }
    }
}