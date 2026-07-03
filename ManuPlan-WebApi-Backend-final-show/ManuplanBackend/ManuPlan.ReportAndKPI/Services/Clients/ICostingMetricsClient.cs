using ManuPlan.ReportAndKPI.DTOs;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public interface ICostingMetricsClient
    {
        Task<ScrapRateMetricsDto> GetScrapRateAsync(DateTime from, DateTime to, CancellationToken ct = default);
        Task<CostSummaryMetricsDto> GetCostSummaryAsync(DateTime from, DateTime to, CancellationToken ct = default);
    }
}
