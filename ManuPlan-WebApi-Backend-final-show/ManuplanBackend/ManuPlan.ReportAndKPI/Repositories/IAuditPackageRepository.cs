using ManuPlan.ReportAndKPI.Models;

namespace ManuPlan.ReportAndKPI.Repositories
{
    public interface IAuditPackageRepository
    {
        Task<IEnumerable<AuditPackage>> GetAllAsync(DateTime? from = null, DateTime? to = null);
        Task<AuditPackage?> GetByIdAsync(Guid id);
        Task<AuditPackage> AddAsync(AuditPackage package);
        Task UpdateAsync(AuditPackage package);
        Task<bool> DeleteAsync(Guid id);
    }
}
