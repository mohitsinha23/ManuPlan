using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Models;

namespace ManuPlan.ReportAndKPI.Services
{
    public interface IKPIService
    {
        Task<IEnumerable<KPI>> GetAllAsync(string? reportingPeriod = null);
        Task<KPI?> GetByIdAsync(Guid id);
        Task<KPI> CreateAsync(KPICreateDto dto);
        Task<bool> UpdateAsync(Guid id, KPIUpdateDto dto);
        Task<KPI?> SnapshotAsync(Guid id, KPISnapshotDto dto);
        Task<bool> DeleteAsync(Guid id);
    }
}
