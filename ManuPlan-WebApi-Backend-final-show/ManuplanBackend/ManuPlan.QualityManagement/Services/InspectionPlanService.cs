using ManuPlan.QualityManagement.Data;
using ManuPlan.QualityManagement.Models;
using ManuPlan.QualityManagement.Repositories;
using ManuPlan.QualityManagement.Services.Clients;

namespace ManuPlan.QualityManagement.Services;

public class InspectionPlanService : IInspectionPlanService
{
    private readonly IInspectionPlanRepository _repository;
    private readonly IAuditService _audit;

    public InspectionPlanService(IInspectionPlanRepository repository, IAuditService audit)
    {
        _repository = repository;
        _audit = audit;
    }

    public async Task<List<InspectionPlanDto>> GetAllAsync()
    {
        var plans = await _repository.GetAllAsync();
        return plans.Select(MapToDto).ToList();
    }

    public async Task<InspectionPlanDto?> GetByIdAsync(Guid id)
    {
        var plan = await _repository.GetByIdAsync(id);
        return plan is null ? null : MapToDto(plan);
    }

    public async Task<InspectionPlanDto> CreateAsync(CreateInspectionPlanDto dto)
    {
        var entity = new InspectionPlan
        {
            PlanID = Guid.NewGuid(),
            ProductID = dto.ProductID,
            Stage = dto.Stage,
            SamplingRuleJSON = dto.SamplingRuleJSON,
            TestsJSON = dto.TestsJSON,
            CreatedByFK = dto.CreatedByFK,
            Status = dto.Status
        };

        var created = await _repository.CreateAsync(entity);

        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.InspectionPlan,
            created.PlanID.ToString(),
            new { created.ProductID, created.Stage, status = created.Status.ToString() });

        return MapToDto(created);
    }

    public async Task<InspectionPlanDto?> UpdateAsync(Guid id, UpdateInspectionPlanDto dto)
    {
        var entity = new InspectionPlan
        {
            PlanID = id,
            ProductID = dto.ProductID,
            Stage = dto.Stage,
            SamplingRuleJSON = dto.SamplingRuleJSON,
            TestsJSON = dto.TestsJSON,
            CreatedByFK = dto.CreatedByFK,
            Status = dto.Status
        };

        var updated = await _repository.UpdateAsync(id, entity);

        if (updated is not null)
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.InspectionPlan,
                id.ToString(),
                new { dto.ProductID, dto.Stage, status = dto.Status.ToString() });

        return updated is null ? null : MapToDto(updated);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        _audit.Log(
            AuditService.Actions.Deleted,
            AuditService.Resources.InspectionPlan,
            id.ToString(),
            new { id });
        return await _repository.DeleteAsync(id);
    }

    private static InspectionPlanDto MapToDto(InspectionPlan p) => new()
    {
        PlanID = p.PlanID,
        ProductID = p.ProductID,
        Stage = p.Stage,
        SamplingRuleJSON = p.SamplingRuleJSON,
        TestsJSON = p.TestsJSON,
        CreatedByFK = p.CreatedByFK,
        Status = p.Status
    };
}
