using ManuPlan.Inventory.Models;

namespace ManuPlan.Inventory.Services;

public interface IStockAlertService
{
    Task<StockAlertDto> CreateAsync(CreateStockAlertDto dto);
    Task<StockAlertDto?> UpdateAsync(Guid alertId, UpdateStockAlertDto dto);
    Task<bool> DeleteAsync(Guid alertId);
    Task<StockAlertDto?> GetByIdAsync(Guid alertId);
    Task<IEnumerable<StockAlertDto>> GetByStatusAsync(string status);
    Task<IEnumerable<StockAlertDto>> GetActiveAlertsAsync();
    Task<IEnumerable<StockAlertDto>> GetByProductAsync(Guid productId);
    Task<IEnumerable<StockAlertDto>> GetByLocationAsync(int locationId);
    Task<IEnumerable<StockAlertDto>> GetByProductAndTypeAsync(Guid productId, string? alertType);
    Task<IEnumerable<StockAlertDto>> GetByProductAndLotAsync(Guid productId, string lotBatch);
    Task CreateThresholdAlertsAsync(Guid productId, int locationId, string lotBatch, decimal currentStock);
    Task UpdateAlertCurrentStockAsync(Guid productId, string lotBatch, int locationId, decimal newCurrentStock);
    Task CheckAndResolveAlertsAsync(Guid productId, string lotBatch, int locationId);
}
