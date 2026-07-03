// ============================================================
// Repositories/CycleCountRepository.cs — CycleCount Data Access
// ============================================================
// Straightforward CRUD using EF Core. Every query includes
// .Include(c => c.Location) so the location name is available
// when the service maps to a DTO.
// ============================================================

using Microsoft.EntityFrameworkCore;
using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public class CycleCountRepository : ICycleCountRepository
{
    private readonly AppDbContext _context;

    public CycleCountRepository(AppDbContext context)
    {
        _context = context;
    }

    // .Include(c => c.Location) joins the Locations table to get the location name.
    public async Task<IEnumerable<CycleCount>> GetAllAsync()
    {
        return await _context.CycleCounts
            .Include(c => c.Location)
            .ToListAsync();
    }

    public async Task<CycleCount?> GetByIdAsync(int id)
    {
        return await _context.CycleCounts
            .Include(c => c.Location)
            .FirstOrDefaultAsync(c => c.CountID == id);
    }

    // Useful for a warehouse supervisor to review all counts done at their location.
    public async Task<IEnumerable<CycleCount>> GetByLocationAsync(int locationId)
    {
        return await _context.CycleCounts
            .Include(c => c.Location)
            .Where(c => c.LocationID == locationId)
            .ToListAsync();
    }

    // After INSERT, reload the record with Location joined so the response has the name.
    public async Task<CycleCount> CreateAsync(CycleCount cycleCount)
    {
        _context.CycleCounts.Add(cycleCount);
        await _context.SaveChangesAsync();

        return await GetByIdAsync(cycleCount.CountID) ?? cycleCount;
    }

    // After UPDATE, reload the record with Location joined.
    public async Task<CycleCount> UpdateAsync(CycleCount cycleCount)
    {
        _context.CycleCounts.Update(cycleCount);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(cycleCount.CountID) ?? cycleCount;
    }

    public async Task<IEnumerable<CycleCount>> GetByDateRangeAsync(DateTime from, DateTime to)
    {
        var fromOffset = new DateTimeOffset(from, TimeSpan.Zero);
        var toOffset = new DateTimeOffset(to, TimeSpan.Zero);

        return await _context.CycleCounts
            .AsNoTracking()
            .Where(c => c.CountedAt >= fromOffset && c.CountedAt <= toOffset)
            .ToListAsync();
    }
}
