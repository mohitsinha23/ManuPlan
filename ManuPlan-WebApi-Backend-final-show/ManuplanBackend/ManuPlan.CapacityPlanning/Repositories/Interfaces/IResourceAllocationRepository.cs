using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Models;

namespace ManuPlan.CapacityPlanning.Repositories.Interfaces
{
    public interface IResourceAllocationRepository
    {
        Task<IEnumerable<ResourceAllocation>> GetByWorkCenterAsync(Guid workCenterId);

        Task<ResourceAllocation> GetByIdAsync(Guid id);

        Task<bool> HasConflictAsync(
            Guid workCenterId,
            DateTime startAt,
            DateTime endAt,
            Guid? excludeId = null);

        Task<ResourceAllocation> CreateAsync(
            ResourceAllocation allocation);

        Task<ResourceAllocation> UpdateAsync(
            ResourceAllocation allocation);

        Task<bool> DeleteAsync(Guid id);
    }
}
