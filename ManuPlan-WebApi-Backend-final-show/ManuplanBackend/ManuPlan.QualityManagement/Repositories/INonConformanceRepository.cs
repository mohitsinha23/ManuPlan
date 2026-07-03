using ManuPlan.QualityManagement.Data;

namespace ManuPlan.QualityManagement.Repositories;

public interface INonConformanceRepository
{
    Task<List<NonConformance>> GetAllAsync();
    Task<NonConformance?> GetByIdAsync(Guid id);
    Task<NonConformance> CreateAsync(NonConformance entity);
    Task<NonConformance?> UpdateAsync(Guid id, NonConformance entity);
    Task<bool> DeleteAsync(Guid id);

    // Date-range query for ReportAndKPI metrics aggregation.
    Task<List<NonConformance>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to);
}
