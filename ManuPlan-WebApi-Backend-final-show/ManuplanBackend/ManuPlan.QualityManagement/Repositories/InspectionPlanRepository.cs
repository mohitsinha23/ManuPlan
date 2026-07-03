using Microsoft.EntityFrameworkCore;
using ManuPlan.QualityManagement.Data;

namespace ManuPlan.QualityManagement.Repositories;

public class InspectionPlanRepository : IInspectionPlanRepository
{
    private readonly AppDbContext _context;

    public InspectionPlanRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<InspectionPlan>> GetAllAsync()
        => await _context.InspectionPlans.ToListAsync();

    public async Task<InspectionPlan?> GetByIdAsync(Guid id)
        => await _context.InspectionPlans.FindAsync(id);

    public async Task<InspectionPlan> CreateAsync(InspectionPlan entity)
    {
        _context.InspectionPlans.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task<InspectionPlan?> UpdateAsync(Guid id, InspectionPlan entity)
    {
        var existing = await _context.InspectionPlans.FindAsync(id);
        if (existing is null) return null;

        existing.ProductID = entity.ProductID;
        existing.Stage = entity.Stage;
        existing.SamplingRuleJSON = entity.SamplingRuleJSON;
        existing.TestsJSON = entity.TestsJSON;
        existing.CreatedByFK = entity.CreatedByFK;
        existing.Status = entity.Status;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var existing = await _context.InspectionPlans.FindAsync(id);
        if (existing is null) return false;

        _context.InspectionPlans.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }
}
