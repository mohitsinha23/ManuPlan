using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Models;

namespace ManuPlan.WorkExecution.Repositories.Interfaces
{
    public interface IProductionLogRepository
    {
        Task<IEnumerable<ProductionLog>> GetAllAsync();

        Task<IEnumerable<ProductionLog>> GetByWorkOrderAsync(Guid woid);

        Task<IEnumerable<ProductionLog>> GetByOperationAsync(Guid opId);

        Task<ProductionLog> CreateAsync(ProductionLog log);

        // Date-range query for ReportAndKPI metrics aggregation.
        Task<IEnumerable<ProductionLog>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to);
    }
}
