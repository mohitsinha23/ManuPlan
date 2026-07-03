// Services/MaintenanceWOService.cs

using ManuPlan.Maintenance.Data;
using ManuPlan.Maintenance.Enums;
using ManuPlan.Maintenance.Models;
using ManuPlan.Maintenance.Models.InterService;
using ManuPlan.Maintenance.Repositories;
using ManuPlan.Maintenance.Services.Clients;

namespace ManuPlan.Maintenance.Services;

public class MaintenanceWOService : IMaintenanceWOService
{
    private readonly IMaintenanceWORepository _repository;
    private readonly IInventoryClientService _inventoryClient;
    private readonly ICapacityPlanningClientService _capacityClient;
    private readonly ILogger<MaintenanceWOService> _logger;
    private readonly IAuditService _audit;

    public MaintenanceWOService(
        IMaintenanceWORepository repository,
        IInventoryClientService inventoryClient,
        ICapacityPlanningClientService capacityClient,
        ILogger<MaintenanceWOService> logger,
        IAuditService audit)
    {
        _repository = repository;
        _inventoryClient = inventoryClient;
        _capacityClient = capacityClient;
        _logger = logger;
        _audit  = audit;
    }

    public async Task<IEnumerable<MaintenanceWODto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        return items.Select(MapToDto);
    }

    public async Task<MaintenanceWODto?> GetByIdAsync(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item is null ? null : MapToDto(item);
    }

    public async Task<IEnumerable<MaintenanceWODto>> GetByPlanAsync(int maintId)
    {
        var items = await _repository.GetByPlanAsync(maintId);
        return items.Select(MapToDto);
    }

    public async Task<IEnumerable<MaintenanceWODto>> GetByWorkCenterAsync(Guid workCenterId)
    {
        var items = await _repository.GetByWorkCenterAsync(workCenterId);
        return items.Select(MapToDto);
    }

    public async Task<IEnumerable<MaintenanceWODto>> GetBreakdownsAsync()
    {
        var items = await _repository.GetBreakdownsAsync();
        return items.Select(MapToDto);
    }

    public async Task<MttrMtbfDto> GetMttrMtbfAsync(Guid workCenterId)
    {
        var allWOs = await _repository.GetByWorkCenterAsync(workCenterId);
        var completedWOs = allWOs.Where(w => w.Status == MaintenanceWOStatus.Completed).ToList();
        var breakdownWOs = completedWOs
            .Where(w => w.MaintID == null)
            .OrderBy(w => w.ReportedAt)
            .ToList();

        var mttr = completedWOs.Count > 0
            ? completedWOs.Average(w => w.DowntimeMinutes)
            : 0.0;

        double mtbf = 0;
        if (breakdownWOs.Count >= 2)
        {
            var gaps = new List<double>();
            for (int i = 1; i < breakdownWOs.Count; i++)
                gaps.Add((breakdownWOs[i].ReportedAt - breakdownWOs[i - 1].ReportedAt).TotalMinutes);
            mtbf = gaps.Average();
        }

        return new MttrMtbfDto
        {
            WorkCenterID = workCenterId,
            MttrMinutes = mttr,
            MtbfMinutes = mtbf,
            TotalBreakdowns = breakdownWOs.Count,
            TotalMaintenanceWOs = completedWOs.Count
        };
    }

    public async Task<MaintenanceWODto> CreateAsync(CreateMaintenanceWODto dto)
    {
        var wo = new MaintenanceWO
        {
            MaintID = dto.MaintID,
            WorkCenterID = dto.WorkCenterID,
            ReportedAt = dto.ReportedAt,
            DowntimeMinutes = dto.DowntimeMinutes,
            PerformedByFK = dto.PerformedByFK,
            Status = dto.Status,
            Notes = dto.Notes
        };
        var created = await _repository.CreateAsync(wo);
        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.MaintenanceWorkOrder,
            created.MWOID.ToString(),
            new { created.WorkCenterID, status = created.Status.ToString(), created.PerformedByFK });

        // ─── Auto-flag WorkCenter as UnderMaintenance ──────────────────
        // Triggers CapacityPlanning to hold all in-progress operations
        // at this work center until maintenance is completed.
        // Skip if WO is already created in Completed/Verified state (back-fill).
        if (created.Status == MaintenanceWOStatus.Reported
            || created.Status == MaintenanceWOStatus.InProgress)
        {
            _logger.LogInformation(
                "MaintenanceWO {MWOID} reported for WC {WCID} — " +
                "flagging WorkCenter as UnderMaintenance in CapacityPlanning",
                created.MWOID, created.WorkCenterID);

            _ = _capacityClient.SetWorkCenterUnderMaintenanceAsync(created.WorkCenterID);
        }
        // ───────────────────────────────────────────────────────────────

        return MapToDto(created);
    }

    public async Task<MaintenanceWODto?> UpdateAsync(int id, UpdateMaintenanceWODto dto)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return null;

        existing.MaintID = dto.MaintID;
        existing.WorkCenterID = dto.WorkCenterID;
        existing.ReportedAt = dto.ReportedAt;
        existing.StartedAt = dto.StartedAt;
        existing.CompletedAt = dto.CompletedAt;
        existing.DowntimeMinutes = dto.DowntimeMinutes;
        existing.PerformedByFK = dto.PerformedByFK;
        existing.Status = dto.Status;
        existing.Notes = dto.Notes;

        var updated = await _repository.UpdateAsync(existing);
        _audit.Log(
            AuditService.Actions.Updated,
            AuditService.Resources.MaintenanceWorkOrder,
            id.ToString(),
            new { existing.WorkCenterID, status = dto.Status.ToString() });
        return MapToDto(updated);
    }

    public async Task<MaintenanceWODto?> CompleteAsync(int id)
    {
        var completed = await _repository.CompleteAsync(id);
        if (completed is null) return null;

        _audit.Log(
            AuditService.Actions.Updated,
            AuditService.Resources.MaintenanceWorkOrder,
            id.ToString(),
            new { completed.WorkCenterID, status = "Completed", completed.PerformedByFK });

        // ─── Auto-restore WorkCenter to Active ─────────────────────────
        // CapacityPlanning will allow operations to resume on this WC.
        _logger.LogInformation(
            "MaintenanceWO {MWOID} completed — restoring WC {WCID} to Active in CapacityPlanning",
            completed.MWOID, completed.WorkCenterID);

        _ = _capacityClient.SetWorkCenterActiveAsync(completed.WorkCenterID);
        // ───────────────────────────────────────────────────────────────

        _logger.LogInformation(
            "MaintenanceWO {MWOID} completed — recording spare parts consumption in Inventory",
            completed.MWOID);

        var movementDto = new InterServiceMaterialMovementDto
        {
            ProductID = completed.WorkCenterID,
            LotBatch = $"MWO-{completed.MWOID}",
            Quantity = 1,
            PerformedByFK = completed.PerformedByFK,
            PerformedAt = DateTimeOffset.UtcNow,
            Reason = "Adjustment",
            ReferenceID = null
        };
        await _inventoryClient.CreateMaterialMovementAsync(movementDto);

        return MapToDto(completed);
    }

    private static MaintenanceWODto MapToDto(MaintenanceWO wo) => new()
    {
        MWOID = wo.MWOID,
        MaintID = wo.MaintID,
        WorkCenterID = wo.WorkCenterID,
        ReportedAt = wo.ReportedAt,
        StartedAt = wo.StartedAt,
        CompletedAt = wo.CompletedAt,
        DowntimeMinutes = wo.DowntimeMinutes,
        PerformedByFK = wo.PerformedByFK,
        Status = wo.Status,
        Notes = wo.Notes,
        IsBreakdown = wo.MaintID == null,
        DurationMinutes = wo.StartedAt.HasValue && wo.CompletedAt.HasValue
            ? (int)(wo.CompletedAt.Value - wo.StartedAt.Value).TotalMinutes
            : null
    };
}
