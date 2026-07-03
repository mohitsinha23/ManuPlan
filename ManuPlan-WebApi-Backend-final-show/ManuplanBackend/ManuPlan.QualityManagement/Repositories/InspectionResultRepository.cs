using Microsoft.EntityFrameworkCore;
using ManuPlan.QualityManagement.Data;

namespace ManuPlan.QualityManagement.Repositories;

public class InspectionResultRepository : IInspectionResultRepository
{
    private readonly AppDbContext _context;

    public InspectionResultRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<InspectionResult>> GetAllAsync()
        => await _context.InspectionResults.Include(r => r.Plan).ToListAsync();

    public async Task<InspectionResult?> GetByIdAsync(Guid id)
        => await _context.InspectionResults.Include(r => r.Plan).FirstOrDefaultAsync(r => r.ResultID == id);

    public async Task<InspectionResult> CreateAsync(InspectionResult entity)
    {
        _context.InspectionResults.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task<InspectionResult?> UpdateAsync(Guid id, InspectionResult entity)
    {
        var existing = await _context.InspectionResults.FindAsync(id);
        if (existing is null) return null;

        existing.PlanID = entity.PlanID;
        existing.WOID = entity.WOID;
        existing.SampleID = entity.SampleID;
        existing.TestResultsJSON = entity.TestResultsJSON;
        existing.InspectorFK = entity.InspectorFK;
        existing.InspectedAt = entity.InspectedAt;
        existing.Verdict = entity.Verdict;
        existing.EvidenceURI = entity.EvidenceURI;
        existing.Status = entity.Status;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var existing = await _context.InspectionResults.FindAsync(id);
        if (existing is null) return false;

        _context.InspectionResults.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<InspectionResult>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to)
    {
        var query = _context.InspectionResults.AsNoTracking()
            .Where(r => r.InspectedAt >= from && r.InspectedAt <= to);

        // Quality module doesn't track ProductID directly on InspectionResult — closest proxy is WOID.
        // ReportAndKPI passes productId; here we treat it as WOID filter when supplied.
        if (productId.HasValue)
            query = query.Where(r => r.WOID == productId.Value);

        return await query.ToListAsync();
    }
}
