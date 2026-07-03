using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public interface IStockAlertRepository
{
    Task<StockAlert> CreateAsync(StockAlert alert);
    Task<bool> UpdateAsync(StockAlert alert);
    Task<bool> DeleteAsync(Guid alertId);
    Task<StockAlert> GetByIdAsync(Guid alertId);
    Task<IEnumerable<StockAlert>> GetByStatusAsync(string status);
    Task<IEnumerable<StockAlert>> GetActiveAlertsAsync();
    Task<IEnumerable<StockAlert>> GetByProductAsync(Guid productId);
    Task<IEnumerable<StockAlert>> GetByLocationAsync(int locationId);
    Task<IEnumerable<StockAlert>> GetByProductAndTypeAsync(Guid productId, string? alertType);
}
