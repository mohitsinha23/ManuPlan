// ============================================================
// Repositories/IInventoryRepository.cs — Repository Contract
// ============================================================
// Defines all the ways inventory records can be read/written.
// The extra query methods (GetByLocation, GetByProduct, GetReorderAlerts)
// are specific to inventory business needs — they're not on every repo.
// ============================================================

using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public interface IInventoryRepository
{
    Task<IEnumerable<InventoryRecord>> GetAllAsync();
    Task<InventoryRecord?> GetByIdAsync(int id);
    // Return all inventory at a given location (e.g. "show me what's in Warehouse A")
    Task<IEnumerable<InventoryRecord>> GetByLocationAsync(int locationId);
    // Return all inventory for a given product across ALL locations
    Task<IEnumerable<InventoryRecord>> GetByProductAsync(Guid productId);
    // Return records where QuantityOnHand <= ReorderPoint (low-stock alert)
    Task<IEnumerable<InventoryRecord>> GetReorderAlertsAsync();
    Task<InventoryRecord> CreateAsync(InventoryRecord inventory);
    Task<InventoryRecord> UpdateAsync(InventoryRecord inventory);
    Task<bool> DeleteAsync(int id);
}
