using ManuPlan.Maintenance.Data;
using ManuPlan.Maintenance.Enums;
using ManuPlan.Maintenance.Models;
using ManuPlan.Maintenance.Repositories;
using ManuPlan.Maintenance.Services.Clients;

namespace ManuPlan.Maintenance.Services;

public class MaintenancePlanService : IMaintenancePlanService
{
    private readonly IMaintenancePlanRepository _repository;
    private readonly IAuditService _audit;

    public MaintenancePlanService(IMaintenancePlanRepository repository, IAuditService audit)
    {
        _repository = repository;
        _audit      = audit;
    }

    public async Task<IEnumerable<MaintenancePlanDto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        return items.Select(MapToDto);
    }

    public async Task<MaintenancePlanDto?> GetByIdAsync(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item is null ? null : MapToDto(item);
    }

    public async Task<IEnumerable<MaintenancePlanDto>> GetByWorkCenterAsync(Guid workCenterId)
    {
        var items = await _repository.GetByWorkCenterAsync(workCenterId);
        return items.Select(MapToDto);
    }

    public async Task<IEnumerable<MaintenancePlanDto>> GetOverdueAsync()
    {
        var items = await _repository.GetOverdueAsync();
        return items.Select(MapToDto);
    }

    public async Task<MaintenancePlanDto> CreateAsync(CreateMaintenancePlanDto dto)
    {
        var plan = new MaintenancePlan
        {
            WorkCenterID = dto.WorkCenterID,
            FrequencyHours = dto.FrequencyHours,
            FrequencyDays = dto.FrequencyDays,
            TaskListJSON = dto.TaskListJSON,
            NextDueAt = dto.NextDueAt,
            Status = dto.Status
        };
        var created = await _repository.CreateAsync(plan);
        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.MaintenancePlan,
            created.MaintID.ToString(),
            new { created.WorkCenterID, created.FrequencyDays, created.Status });
        return MapToDto(created);
    }

    public async Task<MaintenancePlanDto?> UpdateAsync(int id, UpdateMaintenancePlanDto dto)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return null;

        existing.WorkCenterID = dto.WorkCenterID;
        existing.FrequencyHours = dto.FrequencyHours;
        existing.FrequencyDays = dto.FrequencyDays;
        existing.TaskListJSON = dto.TaskListJSON;
        existing.NextDueAt = dto.NextDueAt;
        existing.Status = dto.Status;

        var updated = await _repository.UpdateAsync(existing);
        _audit.Log(
            AuditService.Actions.Updated,
            AuditService.Resources.MaintenancePlan,
            id.ToString(),
            new { existing.WorkCenterID, dto.FrequencyDays, dto.Status });
        return MapToDto(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        _audit.Log(
            AuditService.Actions.Deleted,
            AuditService.Resources.MaintenancePlan,
            id.ToString(),
            new { id });
        return await _repository.DeleteAsync(id);
    }

    private static MaintenancePlanDto MapToDto(MaintenancePlan plan) => new()
    {
        MaintID = plan.MaintID,
        WorkCenterID = plan.WorkCenterID,
        FrequencyHours = plan.FrequencyHours,
        FrequencyDays = plan.FrequencyDays,
        TaskListJSON = plan.TaskListJSON,
        NextDueAt = plan.NextDueAt,
        Status = plan.Status,
        ActiveWOCount = plan.MaintenanceWOs.Count(w =>
            w.Status != MaintenanceWOStatus.Completed &&
            w.Status != MaintenanceWOStatus.Verified)
    };
}
