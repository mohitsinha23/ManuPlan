using Microsoft.EntityFrameworkCore;
using ManuPlan.QualityManagement.Data;

namespace ManuPlan.QualityManagement.Repositories;

public class NonConformanceRepository : INonConformanceRepository
{
    private readonly AppDbContext _context;

    public NonConformanceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<NonConformance>> GetAllAsync()
        => await _context.NonConformances.ToListAsync();

    public async Task<NonConformance?> GetByIdAsync(Guid id)
        => await _context.NonConformances.FindAsync(id);

    public async Task<NonConformance> CreateAsync(NonConformance entity)
    {
        _context.NonConformances.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task<NonConformance?> UpdateAsync(Guid id, NonConformance entity)
    {
        var existing = await _context.NonConformances.FindAsync(id);
        if (existing is null) return null;

        existing.RelatedWOID = entity.RelatedWOID;
        existing.DetectedAt = entity.DetectedAt;
        existing.DetectedByFK = entity.DetectedByFK;
        existing.Description = entity.Description;
        existing.Severity = entity.Severity;
        existing.Disposition = entity.Disposition;
        existing.CAPAJSON = entity.CAPAJSON;
        existing.Status = entity.Status;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var existing = await _context.NonConformances.FindAsync(id);
        if (existing is null) return false;

        _context.NonConformances.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<NonConformance>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to)
    {
        var query = _context.NonConformances.AsNoTracking()
            .Where(n => n.DetectedAt >= from && n.DetectedAt <= to);

        // Closest proxy for product on NonConformance is RelatedWOID; ReportAndKPI passes productId.
        if (productId.HasValue)
            query = query.Where(n => n.RelatedWOID == productId.Value);

        return await query.ToListAsync();
    }
}
