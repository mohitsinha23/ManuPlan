using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Models;
using ManuPlan.ReportAndKPI.Repositories;
using ManuPlan.ReportAndKPI.Services.Clients;

namespace ManuPlan.ReportAndKPI.Services
{
    public class KPIService : IKPIService
    {
        private readonly IKPIRepository _repo;
        private readonly IAuditService _audit;

        public KPIService(IKPIRepository repo, IAuditService audit)
        {
            _repo  = repo;
            _audit = audit;
        }

        public Task<IEnumerable<KPI>> GetAllAsync(string? reportingPeriod = null) =>
            _repo.GetAllAsync(reportingPeriod);

        public Task<KPI?> GetByIdAsync(Guid id) => _repo.GetByIdAsync(id);

        public async Task<KPI> CreateAsync(KPICreateDto dto)
        {
            var kpi = new KPI
            {
                KPIID = Guid.NewGuid(),
                Name = dto.Name,
                Definition = dto.Definition,
                TargetValue = dto.TargetValue,
                CurrentValue = dto.CurrentValue,
                ReportingPeriod = dto.ReportingPeriod,
                LastUpdatedAt = DateTime.UtcNow
            };
            var created = await _repo.AddAsync(kpi);
            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.KPI,
                created.KPIID.ToString(),
                new { created.Name, created.ReportingPeriod, created.TargetValue });
            return created;
        }

        public async Task<bool> UpdateAsync(Guid id, KPIUpdateDto dto)
        {
            var kpi = await _repo.GetByIdAsync(id);
            if (kpi is null) return false;

            kpi.Name = dto.Name;
            kpi.Definition = dto.Definition;
            kpi.TargetValue = dto.TargetValue;
            kpi.CurrentValue = dto.CurrentValue;
            kpi.ReportingPeriod = dto.ReportingPeriod;
            kpi.LastUpdatedAt = DateTime.UtcNow;

            await _repo.UpdateAsync(kpi);
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.KPI,
                id.ToString(),
                new { dto.Name, dto.TargetValue, dto.CurrentValue });
            return true;
        }

        public async Task<KPI?> SnapshotAsync(Guid id, KPISnapshotDto dto)
        {
            var kpi = await _repo.GetByIdAsync(id);
            if (kpi is null) return null;

            kpi.CurrentValue = dto.CurrentValue;
            kpi.LastUpdatedAt = DateTime.UtcNow;

            await _repo.UpdateAsync(kpi);
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.KPI,
                id.ToString(),
                new { dto.CurrentValue, action = "Snapshot" });
            return kpi;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.KPI,
                id.ToString(),
                new { id });
            return await _repo.DeleteAsync(id);
        }
    }
}
