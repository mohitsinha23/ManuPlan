using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Models;

namespace ManuPlan.CapacityPlanning.Repositories.Interfaces
{
    public interface IWorkCenterRepository
    {
        Task<IEnumerable<WorkCenter>> GetAllAsync();

        Task<WorkCenter> GetByIdAsync(Guid id);

        Task<bool> IsNameExistsAsync(
            string name, Guid? excludeId = null);

        Task<WorkCenter> CreateAsync(
            WorkCenter workCenter);

        Task<WorkCenter> UpdateAsync(
            WorkCenter workCenter);

        Task<bool> DeleteAsync(Guid id);
    }
}
