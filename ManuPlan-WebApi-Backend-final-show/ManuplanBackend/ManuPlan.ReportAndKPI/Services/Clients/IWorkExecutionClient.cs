using ManuPlan.ReportAndKPI.DTOs;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public interface IWorkExecutionClient
    {
        Task<List<WorkOrderMetricsDto>> GetWorkOrdersAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default);
        Task<List<OperationMetricsDto>> GetOperationsAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default);
        Task<List<ProductionLogMetricsDto>> GetProductionLogsAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default);
    }
}
