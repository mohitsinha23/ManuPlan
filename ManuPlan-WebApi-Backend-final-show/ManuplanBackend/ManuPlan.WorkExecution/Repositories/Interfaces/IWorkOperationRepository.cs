using Azure;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Models;

namespace ManuPlan.WorkExecution.Repositories.Interfaces
{
    public interface IWorkOperationRepository
    {
        Task<IEnumerable<WorkOperation>> GetByWorkOrderAsync(Guid woid);

        Task<WorkOperation> GetByIdAsync(Guid id);

        Task<bool> IsDuplicateOpSeqAsync(Guid woid, int opSeq);

        Task<WorkOperation> CreateAsync(WorkOperation operation);

        Task<WorkOperation> UpdateAsync(WorkOperation operation);

        Task<bool> DeleteAsync(Guid id);

        Task<IEnumerable<WorkOperation>> GetByWorkCenterAsync(Guid workCenterId);

        Task HoldAllInProgressByWorkCenterAsync(Guid workCenterId);

        // Date-range query for ReportAndKPI metrics aggregation.
        // Filters by operation start time; joins with WorkOrder when productId is provided.
        Task<IEnumerable<WorkOperation>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to);

        Task<IEnumerable<WorkOperation>> GetByAssignedOperatorAsync(Guid operatorId);
    }
}
