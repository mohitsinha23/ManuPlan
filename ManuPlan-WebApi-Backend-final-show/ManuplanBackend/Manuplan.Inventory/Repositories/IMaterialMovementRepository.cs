// ============================================================
// Repositories/IMaterialMovementRepository.cs — Repository Contract
// ============================================================
// Notice there is NO UpdateAsync here — movements are immutable.
// The only "change" allowed is ReverseAsync which voids the movement
// by flipping its status to Reversed.
// ============================================================

using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public interface IMaterialMovementRepository
{
    Task<IEnumerable<MaterialMovement>> GetAllAsync();
    Task<MaterialMovement?> GetByIdAsync(int id);
    // Lot traceability: find every movement (past and present) for a given lot/batch number
    Task<IEnumerable<MaterialMovement>> GetByLotBatchAsync(string lotBatch);
    Task<MaterialMovement> CreateAsync(MaterialMovement movement);
    // Void a movement by marking it Reversed. Returns null if not found or already reversed.
    Task<MaterialMovement?> ReverseAsync(int id);

    // Date-range query for ReportAndKPI metrics aggregation.
    Task<IEnumerable<MaterialMovement>> GetByDateRangeAsync(DateTime from, DateTime to);

    // Idempotency check: returns true if non-reversed WOIssue movements already exist for this WOID.
    Task<bool> ExistsForWOAsync(Guid woid);
}
