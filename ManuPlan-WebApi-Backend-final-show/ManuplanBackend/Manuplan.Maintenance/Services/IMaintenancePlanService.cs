using ManuPlan.Maintenance.Models;

namespace ManuPlan.Maintenance.Services;

public interface IMaintenancePlanService
{
    Task<IEnumerable<MaintenancePlanDto>> GetAllAsync();
    Task<MaintenancePlanDto?> GetByIdAsync(int id);
    Task<IEnumerable<MaintenancePlanDto>> GetByWorkCenterAsync(Guid workCenterId);
    Task<IEnumerable<MaintenancePlanDto>> GetOverdueAsync();
    Task<MaintenancePlanDto> CreateAsync(CreateMaintenancePlanDto dto);
    Task<MaintenancePlanDto?> UpdateAsync(int id, UpdateMaintenancePlanDto dto);
    Task<bool> DeleteAsync(int id);
}
