using ManuPlan.IAM.Models;

namespace ManuPlan.IAM.Services.Interface
{
    public interface IJwtService
    {
        string GenerateToken(User user);
    }
}
