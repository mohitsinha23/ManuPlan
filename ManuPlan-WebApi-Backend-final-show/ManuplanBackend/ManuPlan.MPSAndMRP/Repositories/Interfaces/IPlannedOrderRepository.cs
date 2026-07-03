using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Models;

namespace ManuPlan.MPSAndMRP.Repositories.Interfaces
{
    public interface IPlannedOrderRepository
    {
        Task<IEnumerable<PlannedOrder>> GetAllAsync();
        Task<PlannedOrder> GetByIdAsync(Guid id);
        Task<IEnumerable<PlannedOrder>> GetByRunIdAsync(Guid runId);
        Task<IEnumerable<PlannedOrder>> CreateAsync(List<PlannedOrder> orders);
        Task<PlannedOrder> UpdateAsync(PlannedOrder order);
        Task<bool> DeleteAsync(Guid id);
    }
}
