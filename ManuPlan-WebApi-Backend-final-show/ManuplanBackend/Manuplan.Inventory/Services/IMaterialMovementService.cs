// ============================================================
// Services/IMaterialMovementService.cs — Service Contract
// ============================================================
// No UpdateAsync because movements are immutable once created.
// GetByLotBatchAsync is the core traceability feature:
//   "Show me the full journey of Lot LOT-2024-001"
// ============================================================

using ManuPlan.Inventory.Models;

namespace ManuPlan.Inventory.Services;

public interface IMaterialMovementService
{
    Task<IEnumerable<MaterialMovementDto>> GetAllAsync();
    Task<MaterialMovementDto?> GetByIdAsync(int id);
    // Lot traceability: find every movement ever made for a given lot/batch number
    Task<IEnumerable<MaterialMovementDto>> GetByLotBatchAsync(string lotBatch);
    Task<MaterialMovementDto> CreateAsync(CreateMaterialMovementDto dto);
    // Void the movement by flipping Status to Reversed. Returns null if not found or already reversed.
    Task<MaterialMovementDto?> ReverseAsync(int id);

    // Idempotency check: returns true if non-reversed WOIssue movements already exist for this WOID.
    Task<bool> ExistsForWOAsync(Guid woid);
}
