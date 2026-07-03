using ManuPlan.QualityManagement.Models;

namespace ManuPlan.QualityManagement.Services;

public interface IInspectionPlanService
{
    Task<List<InspectionPlanDto>> GetAllAsync();
    Task<InspectionPlanDto?> GetByIdAsync(Guid id);
    Task<InspectionPlanDto> CreateAsync(CreateInspectionPlanDto dto);
    Task<InspectionPlanDto?> UpdateAsync(Guid id, UpdateInspectionPlanDto dto);
    Task<bool> DeleteAsync(Guid id);
}
