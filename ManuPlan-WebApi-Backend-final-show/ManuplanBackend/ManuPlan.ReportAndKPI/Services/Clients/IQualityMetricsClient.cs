using ManuPlan.ReportAndKPI.DTOs;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public interface IQualityMetricsClient
    {
        Task<InspectionMetricsDto> GetInspectionMetricsAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default);
        Task<NonConformanceMetricsDto> GetNonConformanceMetricsAsync(DateTime from, DateTime to, CancellationToken ct = default);
        Task<List<NonConformanceDetailDto>> GetNonConformanceDetailsAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default);
    }
}
