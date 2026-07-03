using ManuPlan.ReportAndKPI.DTOs;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public interface IInventoryMetricsClient
    {
        Task<List<InventoryLevelDto>> GetInventoryLevelsAsync(DateTime? asOfDate, CancellationToken ct = default);
        Task<MaterialMovementMetricsDto> GetMovementMetricsAsync(DateTime from, DateTime to, CancellationToken ct = default);
        Task<List<CycleCountMetricsDto>> GetCycleCountsAsync(DateTime from, DateTime to, CancellationToken ct = default);
    }
}
