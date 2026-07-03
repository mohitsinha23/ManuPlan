using ManuPlan.Inventory.Data;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.Inventory.Repositories;

public class LotThresholdRepository : ILotThresholdRepository
{
    private readonly AppDbContext _context;

    public LotThresholdRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> CreateAsync(LotThreshold threshold)
    {
        try
        {
            _context.LotThresholds.Add(threshold);
            return await _context.SaveChangesAsync() > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UpdateAsync(LotThreshold threshold)
    {
        try
        {
            _context.LotThresholds.Update(threshold);
            return await _context.SaveChangesAsync() > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DeleteAsync(int thresholdId)
    {
        try
        {
            var threshold = await _context.LotThresholds.FindAsync(thresholdId);
            if (threshold == null) return false;
            _context.LotThresholds.Remove(threshold);
            return await _context.SaveChangesAsync() > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<LotThreshold> GetByIdAsync(int thresholdId)
    {
        return await _context.LotThresholds
            .Include(l => l.Location)
            .FirstOrDefaultAsync(l => l.ThresholdID == thresholdId);
    }

    public async Task<LotThreshold> GetByProductAndLotAsync(Guid productId, int locationId, string lotBatch)
    {
        return await _context.LotThresholds
            .Include(l => l.Location)
            .FirstOrDefaultAsync(l =>
                l.ProductID == productId &&
                l.LocationID == locationId &&
                l.LotBatch == lotBatch);
    }

    public async Task<IEnumerable<LotThreshold>> GetAllAsync()
    {
        return await _context.LotThresholds
            .Include(l => l.Location)
            .ToListAsync();
    }

    public async Task<IEnumerable<LotThreshold>> GetActiveThresholdsAsync()
    {
        return await _context.LotThresholds
            .Include(l => l.Location)
            .Where(l => l.IsActive)
            .ToListAsync();
    }
}
