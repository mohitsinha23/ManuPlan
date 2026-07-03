using ManuPlan.IAM.DTOs;

namespace ManuPlan.IAM.Services.Interface
{
    public interface IAuthService
    {
        Task<string> LoginAsync(LoginDto dto);
        Task LogoutAsync(Guid userId);
        Task<string> VerifyOtpAsync(VerifyOtpDto dto);
    }
}
