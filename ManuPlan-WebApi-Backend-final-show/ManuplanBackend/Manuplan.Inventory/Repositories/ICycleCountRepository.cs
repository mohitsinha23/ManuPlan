// ============================================================
// Repositories/ICycleCountRepository.cs — Repository Contract
// ============================================================
// Cycle counts CAN be updated (e.g. supervisor changes status or
// corrects the counted quantity), unlike material movements.
// No DeleteAsync — counts are kept permanently for audit purposes.
// ============================================================

using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public interface ICycleCountRepository
{
    Task<IEnumerable<CycleCount>> GetAllAsync();
    Task<CycleCount?> GetByIdAsync(int id);
    // Filter counts by location, useful for a warehouse supervisor reviewing their area
    Task<IEnumerable<CycleCount>> GetByLocationAsync(int locationId);
    Task<CycleCount> CreateAsync(CycleCount cycleCount);
    Task<CycleCount> UpdateAsync(CycleCount cycleCount); // Allows status changes and quantity corrections

    // Date-range query for ReportAndKPI metrics aggregation.
    Task<IEnumerable<CycleCount>> GetByDateRangeAsync(DateTime from, DateTime to);
}
