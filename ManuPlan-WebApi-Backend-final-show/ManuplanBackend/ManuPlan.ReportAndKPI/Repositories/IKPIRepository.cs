using ManuPlan.ReportAndKPI.Models;

namespace ManuPlan.ReportAndKPI.Repositories
{
    public interface IKPIRepository
    {
        Task<IEnumerable<KPI>> GetAllAsync(string? reportingPeriod = null);
        Task<KPI?> GetByIdAsync(Guid id);
        Task<KPI> AddAsync(KPI kpi);
        Task UpdateAsync(KPI kpi);
        Task<bool> DeleteAsync(Guid id);
    }
}
