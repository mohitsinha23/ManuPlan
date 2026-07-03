using ManuPlan.IAM.DTOs;


namespace ManuPlan.IAM.Services.Interface
{
    public interface IUserService
    {
        Task<IEnumerable<UserResponseDto>> GetAllUsersAsync();
        Task<UserResponseDto?> GetUserByIdAsync(Guid id);
        Task AddUserAsync(CreateUserDto dto);
        Task UpdateUserAsync(Guid id, UpdateUserDto dto);
        Task ChangeUserStatusAsync(Guid id, UpdateUserStatusDto dto);
        Task ChangeUserRoleAsync(Guid id, UpdateUserRoleDto dto);
        Task ChangePasswordAsync(Guid id, ChangePasswordDto dto);
        Task DeleteUserAsync(Guid id);
    }
}