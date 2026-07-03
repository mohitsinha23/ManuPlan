using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Models;

namespace ManuPlan.WorkExecution.Repositories.Interfaces
{
    public interface IWorkOrderRepository
    {
        Task<IEnumerable<WorkOrder>> GetAllAsync();

        Task<WorkOrder> GetByIdAsync(Guid id);

        Task<WorkOrder> CreateAsync(WorkOrder workOrder);

        Task<WorkOrder> UpdateAsync(WorkOrder workOrder);

        Task<bool> DeleteAsync(Guid id);

        // Date-range query for ReportAndKPI metrics aggregation.
        Task<IEnumerable<WorkOrder>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to);
    }
}
