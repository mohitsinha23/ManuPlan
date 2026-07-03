using ManuPlan.Maintenance.Data;

namespace ManuPlan.Maintenance.Repositories;

public interface IMaintenanceWORepository
{
    Task<IEnumerable<MaintenanceWO>> GetAllAsync();
    Task<MaintenanceWO?> GetByIdAsync(int id);
    Task<IEnumerable<MaintenanceWO>> GetByPlanAsync(int maintId);
    Task<IEnumerable<MaintenanceWO>> GetByWorkCenterAsync(Guid workCenterId);
    Task<IEnumerable<MaintenanceWO>> GetBreakdownsAsync();
    Task<MaintenanceWO> CreateAsync(MaintenanceWO wo);
    Task<MaintenanceWO> UpdateAsync(MaintenanceWO wo);
    Task<MaintenanceWO?> CompleteAsync(int id);
}
