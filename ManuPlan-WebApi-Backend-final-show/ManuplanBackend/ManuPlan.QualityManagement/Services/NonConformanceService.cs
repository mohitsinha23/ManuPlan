// Services/NonConformanceService.cs

using ManuPlan.QualityManagement.Data;
using ManuPlan.QualityManagement.Enums;
using ManuPlan.QualityManagement.Models;
using ManuPlan.QualityManagement.Models.InterService;
using ManuPlan.QualityManagement.Repositories;
using ManuPlan.QualityManagement.Services.Clients;

namespace ManuPlan.QualityManagement.Services;

public class NonConformanceService : INonConformanceService
{
    private readonly INonConformanceRepository _repository;
    private readonly IMaintenanceClientService _maintenanceClient;
    private readonly IInventoryClientService _inventoryClient;
    private readonly ILogger<NonConformanceService> _logger;
    private readonly IAuditService _audit;

    public NonConformanceService(
        INonConformanceRepository repository,
        IMaintenanceClientService maintenanceClient,
        IInventoryClientService inventoryClient,
        ILogger<NonConformanceService> logger,
        IAuditService audit)
    {
        _repository = repository;
        _maintenanceClient = maintenanceClient;
        _inventoryClient = inventoryClient;
        _logger = logger;
        _audit = audit;
    }

    public async Task<List<NonConformanceDto>> GetAllAsync()
    {
        var ncs = await _repository.GetAllAsync();
        return ncs.Select(MapToDto).ToList();
    }

    public async Task<NonConformanceDto?> GetByIdAsync(Guid id)
    {
        var nc = await _repository.GetByIdAsync(id);
        return nc is null ? null : MapToDto(nc);
    }

    public async Task<NonConformanceDto> CreateAsync(CreateNonConformanceDto dto)
    {
        var entity = new NonConformance
        {
            NCID = Guid.NewGuid(),
            RelatedWOID = dto.RelatedWOID,
            DetectedAt = dto.DetectedAt,
            DetectedByFK = dto.DetectedByFK,
            Description = dto.Description,
            Severity = dto.Severity,
            Disposition = dto.Disposition,
            CAPAJSON = dto.CAPAJSON,
            Status = dto.Status
        };

        var created = await _repository.CreateAsync(entity);

        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.NonConformance,
            created.NCID.ToString(),
            new { created.RelatedWOID, severity = created.Severity.ToString(), status = created.Status.ToString() });

        if (dto.Severity == NCSeverity.Critical)
        {
            _logger.LogInformation(
                "Critical NonConformance {NCID} detected — raising breakdown MaintenanceWO",
                created.NCID);

            var woDto = new InterServiceMaintenanceWODto
            {
                MaintID = null,
                WorkCenterID = Guid.Empty,
                ReportedAt = DateTimeOffset.UtcNow,
                DowntimeMinutes = 0,
                PerformedByFK = dto.DetectedByFK,
                Status = "Reported",
                Notes = $"Auto-raised for Critical NC {created.NCID}: {dto.Description}"
            };
            await _maintenanceClient.CreateMaintenanceWOAsync(woDto);
        }

        return MapToDto(created);
    }

    public async Task<NonConformanceDto?> UpdateAsync(Guid id, UpdateNonConformanceDto dto)
    {
        if ((dto.Status == NCStatus.Resolved || dto.Status == NCStatus.Closed) && dto.Disposition is null)
            throw new InvalidOperationException(
                "Disposition must be set before transitioning a NonConformance to Resolved or Closed.");

        var entity = new NonConformance
        {
            NCID = id,
            RelatedWOID = dto.RelatedWOID,
            DetectedAt = dto.DetectedAt,
            DetectedByFK = dto.DetectedByFK,
            Description = dto.Description,
            Severity = dto.Severity,
            Disposition = dto.Disposition,
            CAPAJSON = dto.CAPAJSON,
            Status = dto.Status
        };

        // Read the original NC to recover the held lot (stored in CAPAJSON at auto-creation)
        var original = await _repository.GetByIdAsync(id);

        var updated = await _repository.UpdateAsync(id, entity);

        if (updated is not null)
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.NonConformance,
                id.ToString(),
                new { severity = dto.Severity.ToString(), status = dto.Status.ToString(), dto.Disposition });

        // On Close/Resolve → auto-release the quality hold for the held lot (fire-and-forget)
        if (updated is not null && (dto.Status == NCStatus.Resolved || dto.Status == NCStatus.Closed))
        {
            _ = TryReleaseHeldLotAsync(original?.CAPAJSON, dto.DetectedByFK, id);
        }

        return updated is null ? null : MapToDto(updated);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        _audit.Log(
            AuditService.Actions.Deleted,
            AuditService.Resources.NonConformance,
            id.ToString(),
            new { id });
        return await _repository.DeleteAsync(id);
    }

    // Parses the NC's CAPAJSON for the held lot and asks Inventory to release the hold.
    // Fire-and-forget — NC closure must never be blocked by inventory issues.
    private async Task TryReleaseHeldLotAsync(string? capaJson, Guid performedBy, Guid ncId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(capaJson)) return;

            using var doc = System.Text.Json.JsonDocument.Parse(capaJson);
            var root = doc.RootElement;
            if (!root.TryGetProperty("lotBatch", out var lotEl)) return;

            var lotBatch = lotEl.GetString();
            if (string.IsNullOrWhiteSpace(lotBatch)) return;

            Guid productId = Guid.Empty;
            if (root.TryGetProperty("productID", out var pEl) && Guid.TryParse(pEl.GetString(), out var pid))
                productId = pid;

            var released = await _inventoryClient.ReleaseLotHoldAsync(new InterServiceLotHoldDto
            {
                ProductID     = productId,
                LotBatch      = lotBatch,
                Quantity      = 1,
                PerformedByFK = performedBy,
                ReferenceID   = ncId,
                Notes         = $"Auto-release: NC {ncId} closed."
            });

            if (released)
                _logger.LogInformation("Quality hold released for lot {LotBatch} on NC {NCID} closure.", lotBatch, ncId);
            else
                _logger.LogWarning("Could not release quality hold for lot {LotBatch} on NC {NCID} closure.", lotBatch, ncId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error while releasing held lot on NC {NCID} closure. NC close unaffected.", ncId);
        }
    }

    private static NonConformanceDto MapToDto(NonConformance n) => new()
    {
        NCID = n.NCID,
        RelatedWOID = n.RelatedWOID,
        DetectedAt = n.DetectedAt,
        DetectedByFK = n.DetectedByFK,
        Description = n.Description,
        Severity = n.Severity,
        Disposition = n.Disposition,
        CAPAJSON = n.CAPAJSON,
        Status = n.Status
    };
}
