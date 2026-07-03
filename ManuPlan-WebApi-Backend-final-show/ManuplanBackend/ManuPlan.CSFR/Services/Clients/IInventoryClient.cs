using ManuPlan.CSFR.DTOs;

namespace ManuPlan.CSFR.Services.Clients
{
    public interface IInventoryClient
    {
        // Get total consumed quantity across all WOIssue movements for a WO.
        // Used by auto-cost-calculation to determine material consumption.
        Task<decimal> GetTotalConsumedQtyForWoAsync(Guid woid, CancellationToken ct = default);
    }
}
