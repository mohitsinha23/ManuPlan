using ManuPlan.QualityManagement.Data;

namespace ManuPlan.QualityManagement.Repositories;

public interface IInspectionPlanRepository
{
    Task<List<InspectionPlan>> GetAllAsync();
    Task<InspectionPlan?> GetByIdAsync(Guid id);
    Task<InspectionPlan> CreateAsync(InspectionPlan entity);
    Task<InspectionPlan?> UpdateAsync(Guid id, InspectionPlan entity);
    Task<bool> DeleteAsync(Guid id);
}
