using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Models;

namespace ManuPlan.ReportAndKPI.Services
{
    public interface IAuditPackageService
    {
        Task<IEnumerable<AuditPackage>> GetAllAsync(DateTime? from = null, DateTime? to = null);
        Task<AuditPackage?> GetByIdAsync(Guid id);
        Task<AuditPackage> CreateAsync(AuditPackageCreateDto dto);
        Task<bool> UpdateAsync(Guid id, AuditPackageUpdateDto dto);
        Task<bool> DeleteAsync(Guid id);
    }
}
