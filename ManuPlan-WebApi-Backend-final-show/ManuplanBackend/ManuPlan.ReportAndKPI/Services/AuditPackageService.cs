using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Models;
using ManuPlan.ReportAndKPI.Repositories;
using ManuPlan.ReportAndKPI.Services.Clients;

namespace ManuPlan.ReportAndKPI.Services
{
    public class AuditPackageService : IAuditPackageService
    {
        private readonly IAuditPackageRepository _repo;
        private readonly IAuditService _audit;

        public AuditPackageService(IAuditPackageRepository repo, IAuditService audit)
        {
            _repo  = repo;
            _audit = audit;
        }

        public Task<IEnumerable<AuditPackage>> GetAllAsync(DateTime? from = null, DateTime? to = null) =>
            _repo.GetAllAsync(from, to);

        public Task<AuditPackage?> GetByIdAsync(Guid id) => _repo.GetByIdAsync(id);

        public async Task<AuditPackage> CreateAsync(AuditPackageCreateDto dto)
        {
            var package = new AuditPackage
            {
                PackageID = Guid.NewGuid(),
                PeriodStart = dto.PeriodStart,
                PeriodEnd = dto.PeriodEnd,
                ContentsJSON = dto.ContentsJSON,
                GeneratedAt = DateTime.UtcNow,
                PackageURI = dto.PackageURI
            };
            var created = await _repo.AddAsync(package);
            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.AuditPackage,
                created.PackageID.ToString(),
                new { created.PeriodStart, created.PeriodEnd });
            return created;
        }

        public async Task<bool> UpdateAsync(Guid id, AuditPackageUpdateDto dto)
        {
            var package = await _repo.GetByIdAsync(id);
            if (package is null) return false;

            package.PeriodStart = dto.PeriodStart;
            package.PeriodEnd = dto.PeriodEnd;
            package.ContentsJSON = dto.ContentsJSON;
            package.PackageURI = dto.PackageURI;

            await _repo.UpdateAsync(package);
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.AuditPackage,
                id.ToString(),
                new { dto.PeriodStart, dto.PeriodEnd });
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.AuditPackage,
                id.ToString(),
                new { id });
            return await _repo.DeleteAsync(id);
        }
    }
}
