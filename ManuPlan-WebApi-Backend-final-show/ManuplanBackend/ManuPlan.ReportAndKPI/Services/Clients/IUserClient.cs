
using ManuPlan.ReportAndKPI.DTOs;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public interface IUserClient
    {
        Task<ExternalUserDto?> GetByIdAsync(Guid userId, CancellationToken ct = default);
        Task<bool> ExistsAsync(Guid userId, CancellationToken ct = default);
    }
}