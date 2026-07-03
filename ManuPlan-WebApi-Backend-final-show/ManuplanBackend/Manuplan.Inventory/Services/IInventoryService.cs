// ============================================================
// Services/IInventoryService.cs — Service Contract
// ============================================================
// All methods return DTOs, never raw InventoryRecord entities.
// The service is responsible for filtering by location/product
// and for triggering the reorder-alert check.
// ============================================================

using ManuPlan.Inventory.Models;

namespace ManuPlan.Inventory.Services;

public interface IInventoryService
{
    Task<IEnumerable<InventoryDto>> GetAllAsync();
    Task<InventoryDto?> GetByIdAsync(int id);
    Task<IEnumerable<InventoryDto>> GetByLocationAsync(int locationId);
    Task<IEnumerable<InventoryDto>> GetByProductAsync(Guid productId);
    // Returns records where QuantityOnHand <= ReorderPoint (low stock warning)
    Task<IEnumerable<InventoryDto>> GetReorderAlertsAsync();
    Task<InventoryDto> CreateAsync(CreateInventoryDto dto);
    Task<InventoryDto?> UpdateAsync(int id, UpdateInventoryDto dto);
    Task<bool> DeleteAsync(int id);
}
