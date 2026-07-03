using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Enums;
using ManuPlan.ReportAndKPI.Models;
using ManuPlan.ReportAndKPI.Repositories;
using ManuPlan.ReportAndKPI.Services.Clients;

namespace ManuPlan.ReportAndKPI.Services
{
    public class ReportService : IReportService
    {
        private readonly IReportRepository _repo;
        private readonly IUserClient _userClient;
        private readonly IAuditService _audit;

        public ReportService(IReportRepository repo, IUserClient userClient, IAuditService audit)
        {
            _repo = repo;
            _userClient = userClient;
            _audit = audit;
        }

        public async Task<IEnumerable<ReportResponseDto>> GetAllAsync(ReportScope? scope = null, DateTime? from =
null, DateTime? to = null)
        {
            var reports = (await _repo.GetAllAsync(scope, from, to)).ToList();

            // Batch: fetch each distinct user once.
            var distinctUserIds = reports.Select(r => r.GeneratedByFK).Distinct().ToList();
            var nameByUserId = new Dictionary<Guid, string>();
            foreach (var uid in distinctUserIds)
            {
                var user = await _userClient.GetByIdAsync(uid);
                nameByUserId[uid] = user?.FullName ?? "Unknown";
            }

            return reports.Select(r => MapToResponse(r, nameByUserId[r.GeneratedByFK]));
        }

        public async Task<ReportResponseDto?> GetByIdAsync(Guid id)
        {
            var report = await _repo.GetByIdAsync(id);
            if (report is null) return null;

            var user = await _userClient.GetByIdAsync(report.GeneratedByFK);
            return MapToResponse(report, user?.FullName ?? "Unknown");
        }

        public async Task<ReportResponseDto> CreateAsync(ReportCreateDto dto)
        {
            // PDF rule #4: validate on Create — throw if user doesn't exist.
            if (!await _userClient.ExistsAsync(dto.GeneratedByFK))
                throw new ArgumentException("User not found!", nameof(dto.GeneratedByFK));

            var report = new Report
            {
                ReportID = Guid.NewGuid(),
                Scope = dto.Scope,
                ParametersJSON = dto.ParametersJSON,
                MetricsJSON = dto.MetricsJSON,
                GeneratedByFK = dto.GeneratedByFK,
                GeneratedAt = DateTime.UtcNow,
                ReportURI = dto.ReportURI
            };
            await _repo.AddAsync(report);
            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.Report,
                report.ReportID.ToString(),
                new { report.Scope, report.GeneratedByFK });

            var user = await _userClient.GetByIdAsync(report.GeneratedByFK);
            return MapToResponse(report, user?.FullName ?? "Unknown");
        }

        public async Task<bool> UpdateAsync(Guid id, ReportUpdateDto dto)
        {
            var report = await _repo.GetByIdAsync(id);
            if (report is null) return false;

            // GeneratedByFK is not in ReportUpdateDto, so no FK re-validation needed.
            report.Scope = dto.Scope;
            report.ParametersJSON = dto.ParametersJSON;
            report.MetricsJSON = dto.MetricsJSON;
            report.ReportURI = dto.ReportURI;

            await _repo.UpdateAsync(report);
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.Report,
                id.ToString(),
                new { scope = dto.Scope.ToString() });
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.Report,
                id.ToString(),
                new { id });
            return await _repo.DeleteAsync(id);
        }

        private static ReportResponseDto MapToResponse(Report r, string generatedByName) => new()
        {
            ReportID = r.ReportID,
            Scope = r.Scope,
            ParametersJSON = r.ParametersJSON,
            MetricsJSON = r.MetricsJSON,
            GeneratedByFK = r.GeneratedByFK,
            GeneratedByName = generatedByName,
            GeneratedAt = r.GeneratedAt,
            ReportURI = r.ReportURI
        };
    }
}
