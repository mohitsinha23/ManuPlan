using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Enums;
using ManuPlan.IAM.Models;

using ManuPlan.IAM.Repository.Interfaces;
using ManuPlan.IAM.Services.Interface;
using ManuPlan.IAM.Helpers;

namespace ManuPlan.IAM.Services.Implementation
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IAuditLogService _auditLogService;

        public UserService(IUserRepository userRepository,IAuditLogService auditLogService)
        {
            _userRepository = userRepository;
            _auditLogService = auditLogService;
        }

        public async Task<IEnumerable<UserResponseDto>> GetAllUsersAsync()
        {
            var users = await _userRepository.GetAllAsync();
            return users.Select(u => new UserResponseDto
            {
                UserId = u.UserId,
                Name = u.Name,
                Email = u.Email,
                Role = u.Role,
                Status = u.Status,
                CreatedAt = u.CreatedAt
            });

        }

        public async Task<UserResponseDto?> GetUserByIdAsync(Guid id)
        {
            var user = await _userRepository.GetByIdAsync(id);
            if (user == null)
                throw new NotFoundException(ErrorMessages.UserNotFound);  // was: return null
            return new UserResponseDto
            {
                UserId = user.UserId,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                Status = user.Status,
                CreatedAt = user.CreatedAt
            };
        }

        public async Task AddUserAsync(CreateUserDto dto)
        {
            var allUsers = await _userRepository.GetAllAsync();
            var existing = allUsers.FirstOrDefault(u => u.Email == dto.Email);
            if (existing != null)
                throw new ConflictException(ErrorMessages.EmailExists);  // was: Exception

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Name = dto.Name,
                Email = dto.Email,
                Role = dto.Role,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Status = UserStatus.Active,
                MFAEnabled = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _userRepository.AddAsync(user);

            await _auditLogService.AddAsync(new CreateAuditLogDto
            {
                UserId = user.UserId,
                Action = AuditActions.Created,
                ResourceType = ResourceType.User,
                ResourceID = user.UserId.ToString(),
                DetailsJSON = $"User {user.Name} created"
            });
        }

        public async Task UpdateUserAsync(Guid id, UpdateUserDto dto)
        {
            var existing = await _userRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.UserNotFound);

            // Email uniqueness — only if email actually changed, exclude self from search
            if (existing.Email != dto.Email)
            {
                var allUsers = await _userRepository.GetAllAsync();
                if (allUsers.Any(u => u.UserId != id && u.Email == dto.Email))
                    throw new ConflictException(ErrorMessages.EmailExists);
            }

            existing.Name      = dto.Name;
            existing.Email     = dto.Email;
            existing.Role      = dto.Role;
            existing.UpdatedAt = DateTime.UtcNow;
           

            await _userRepository.UpdateAsync(existing);

            await _auditLogService.AddAsync(new CreateAuditLogDto
            {
                UserId       = id,
                Action       = AuditActions.Updated,
                ResourceType = ResourceType.User,
                ResourceID   = id.ToString(),
                DetailsJSON  = $"User {existing.Name} updated by admin (name/email/role)"
            });
        }

        public async Task DeleteUserAsync(Guid id)
        {
            var existing = await _userRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.UserNotFound);  // was: Exception

            await _auditLogService.AddAsync(new CreateAuditLogDto
            {
                UserId = id,
                Action = AuditActions.Deleted,
                ResourceType = ResourceType.User,
                ResourceID = id.ToString(),
                DetailsJSON = $"User {existing.Name} deleted"
            });

            await _userRepository.DeleteAsync(id);
        }
        public async Task ChangeUserStatusAsync(Guid id, UpdateUserStatusDto dto)
        {
            var existing = await _userRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.UserNotFound);

            existing.Status = dto.Status;
            existing.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(existing);

            await _auditLogService.AddAsync(new CreateAuditLogDto
            {
                UserId = id,
                Action = AuditActions.StatusChanged,
                ResourceType = ResourceType.User,
                ResourceID = id.ToString(),
                DetailsJSON = $"User {existing.Name} status changed to {dto.Status}"
            });
        }

        public async Task ChangeUserRoleAsync(Guid id, UpdateUserRoleDto dto)
        {
            var existing = await _userRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.UserNotFound);

            existing.Role = dto.Role;
            existing.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(existing);

            await _auditLogService.AddAsync(new CreateAuditLogDto
            {
                UserId = id,
                Action = AuditActions.RoleChanged,
                ResourceType = ResourceType.User,
                ResourceID = id.ToString(),
                DetailsJSON = $"User {existing.Name} role changed to {dto.Role}"
            });
        }
        public async Task ChangePasswordAsync(Guid id, ChangePasswordDto dto)
        {
            var existing = await _userRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.UserNotFound);

            existing.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            existing.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(existing);

            await _auditLogService.AddAsync(new CreateAuditLogDto
            {
                UserId = id,
                Action = AuditActions.PasswordChanged,
                ResourceType = ResourceType.User,
                ResourceID = id.ToString(),
                DetailsJSON = $"User {existing.Name} changed their password"
            });
        }
    }
}