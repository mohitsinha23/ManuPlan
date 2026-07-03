using ManuPlan.Maintenance.Models;

namespace ManuPlan.Maintenance.Services;

public interface IMaintenanceWOService
{
    Task<IEnumerable<MaintenanceWODto>> GetAllAsync();
    Task<MaintenanceWODto?> GetByIdAsync(int id);
    Task<IEnumerable<MaintenanceWODto>> GetByPlanAsync(int maintId);
    Task<IEnumerable<MaintenanceWODto>> GetByWorkCenterAsync(Guid workCenterId);
    Task<IEnumerable<MaintenanceWODto>> GetBreakdownsAsync();
    Task<MttrMtbfDto> GetMttrMtbfAsync(Guid workCenterId);
    Task<MaintenanceWODto> CreateAsync(CreateMaintenanceWODto dto);
    Task<MaintenanceWODto?> UpdateAsync(int id, UpdateMaintenanceWODto dto);
    Task<MaintenanceWODto?> CompleteAsync(int id);
}
