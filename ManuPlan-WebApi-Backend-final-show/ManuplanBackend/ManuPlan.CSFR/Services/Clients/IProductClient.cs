using ManuPlan.CSFR.DTOs;

namespace ManuPlan.CSFR.Services.Clients
{
    public interface IProductClient
    {
        Task<ExternalProductDto?> GetByIdAsync(Guid productId, CancellationToken ct = default);
        Task<bool> ExistsAsync(Guid productId, CancellationToken ct = default);
    }
}