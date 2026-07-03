using ManuPlan.QualityManagement.Models;

namespace ManuPlan.QualityManagement.Services;

public interface INonConformanceService
{
    Task<List<NonConformanceDto>> GetAllAsync();
    Task<NonConformanceDto?> GetByIdAsync(Guid id);
    Task<NonConformanceDto> CreateAsync(CreateNonConformanceDto dto);
    Task<NonConformanceDto?> UpdateAsync(Guid id, UpdateNonConformanceDto dto);
    Task<bool> DeleteAsync(Guid id);
}
