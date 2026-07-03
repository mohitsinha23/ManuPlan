// ============================================================
// Services/ICycleCountService.cs — Service Contract
// ============================================================
// Cycle counts support both create AND update (unlike movements).
// UpdateAsync is used when a supervisor confirms, disputes, or
// adjusts a count after it's been submitted.
// ============================================================

using ManuPlan.Inventory.Models;

namespace ManuPlan.Inventory.Services;

public interface ICycleCountService
{
    Task<IEnumerable<CycleCountDto>> GetAllAsync();
    Task<CycleCountDto?> GetByIdAsync(int id);
    // Filter by location for supervisor review workflow
    Task<IEnumerable<CycleCountDto>> GetByLocationAsync(int locationId);
    Task<CycleCountDto> CreateAsync(CreateCycleCountDto dto);
    // Update count results or change the status (e.g. Pending → Confirmed)
    Task<CycleCountDto?> UpdateAsync(int id, UpdateCycleCountDto dto);

    // Supervisor resolves a Pending discrepancy. When Action == Adjusted, also writes
    // an Adjustment MaterialMovement so Inventories.QuantityOnHand matches CountedQty.
    Task<CycleCountDto?> ResolveAsync(int id, ResolveCycleCountDto dto, Guid supervisorUserId);
}
