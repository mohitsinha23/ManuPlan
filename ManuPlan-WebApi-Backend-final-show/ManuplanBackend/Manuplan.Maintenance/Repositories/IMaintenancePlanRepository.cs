using ManuPlan.Maintenance.Data;

namespace ManuPlan.Maintenance.Repositories;

public interface IMaintenancePlanRepository
{
    Task<IEnumerable<MaintenancePlan>> GetAllAsync();
    Task<MaintenancePlan?> GetByIdAsync(int id);
    Task<IEnumerable<MaintenancePlan>> GetByWorkCenterAsync(Guid workCenterId);
    Task<IEnumerable<MaintenancePlan>> GetOverdueAsync();
    Task<MaintenancePlan> CreateAsync(MaintenancePlan plan);
    Task<MaintenancePlan> UpdateAsync(MaintenancePlan plan);
    Task<bool> DeleteAsync(int id);
}
