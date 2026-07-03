using ManuPlan.QualityManagement.Models;

namespace ManuPlan.QualityManagement.Services;

public interface IInspectionResultService
{
    Task<List<InspectionResultDto>> GetAllAsync();
    Task<InspectionResultDto?> GetByIdAsync(Guid id);
    Task<InspectionResultDto> CreateAsync(CreateInspectionResultDto dto);
    Task<InspectionResultDto?> UpdateAsync(Guid id, UpdateInspectionResultDto dto);
    Task<bool> DeleteAsync(Guid id);

    // Auto-trigger from WorkExecution on WO completion.
    // Creates a Pending InspectionResult for the product's active InspectionPlan.
    Task<WOTriggerResultDto> TriggerOnWOCompleteAsync(WOTriggerDto dto);
}
