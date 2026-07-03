using ManuPlan.ReportAndKPI.DTOs;

namespace ManuPlan.ReportAndKPI.Services
{
    // Aggregates data from WorkExecution, Quality, Inventory and CSFR (Costing) services
    // into typed report metric DTOs that ReportsController persists in Report.MetricsJSON.
    public interface IReportAggregationService
    {
        Task<ProductionReportMetricsDto> GenerateProductionAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default);
        Task<QualityReportMetricsDto> GenerateQualityAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default);
        Task<InventoryReportMetricsDto> GenerateInventoryAsync(DateTime from, DateTime to, CancellationToken ct = default);
        Task<FinanceReportMetricsDto> GenerateFinanceAsync(DateTime from, DateTime to, CancellationToken ct = default);
    }
}
