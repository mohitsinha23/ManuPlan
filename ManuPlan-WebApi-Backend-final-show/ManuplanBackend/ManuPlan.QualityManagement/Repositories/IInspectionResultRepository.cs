using ManuPlan.QualityManagement.Data;

namespace ManuPlan.QualityManagement.Repositories;

public interface IInspectionResultRepository
{
    Task<List<InspectionResult>> GetAllAsync();
    Task<InspectionResult?> GetByIdAsync(Guid id);
    Task<InspectionResult> CreateAsync(InspectionResult entity);
    Task<InspectionResult?> UpdateAsync(Guid id, InspectionResult entity);
    Task<bool> DeleteAsync(Guid id);

    // Date-range query for ReportAndKPI metrics aggregation.
    // productId filters by WOID (caller resolves product → WO mapping; for now we treat productId as WOID filter when provided).
    Task<List<InspectionResult>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to);
}
