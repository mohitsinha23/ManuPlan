
using ManuPlan.CSFR.DTOs;

namespace ManuPlan.CSFR.Services.Clients
{
    public interface IWorkOrderClient
    {
        Task<ExternalWorkOrderDto?> GetByIdAsync(Guid woid, CancellationToken ct = default);
        Task<bool> ExistsAsync(Guid woid, CancellationToken ct = default);
    }
}