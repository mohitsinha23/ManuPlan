using ManuPlan.CSFR.DTOs;

namespace ManuPlan.CSFR.Services
{
    public interface ICostingReportService
    {
        Task<VarianceDto> GetVarianceAsync(Guid woid, decimal standardCost);
        Task<IEnumerable<GLExportLineDto>> GetGLExportAsync(DateTime? from = null, DateTime? to = null);
        Task<ScrapRateDto> GetScrapRateAsync(DateTime? from = null, DateTime? to = null);
        Task<CostSummaryDto> GetCostSummaryAsync(DateTime? from = null, DateTime? to = null);
    }
}
