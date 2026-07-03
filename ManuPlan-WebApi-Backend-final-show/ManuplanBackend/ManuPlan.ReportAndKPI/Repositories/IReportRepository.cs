using ManuPlan.ReportAndKPI.Enums;
using ManuPlan.ReportAndKPI.Models;

namespace ManuPlan.ReportAndKPI.Repositories
{
    public interface IReportRepository
    {
        Task<IEnumerable<Report>> GetAllAsync(ReportScope? scope = null, DateTime? from = null, DateTime? to = null);
        Task<Report?> GetByIdAsync(Guid id);
        Task<Report> AddAsync(Report report);
        Task UpdateAsync(Report report);
        Task<bool> DeleteAsync(Guid id);
    }
}
