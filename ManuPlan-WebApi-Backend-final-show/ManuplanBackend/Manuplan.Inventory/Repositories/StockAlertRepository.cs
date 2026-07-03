using ManuPlan.Inventory.Data;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.Inventory.Repositories;

public class StockAlertRepository : IStockAlertRepository
{
    private readonly AppDbContext _context;

    public StockAlertRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<StockAlert> CreateAsync(StockAlert alert)
    {
        _context.StockAlerts.Add(alert);
        await _context.SaveChangesAsync();
        return alert;
    }

    public async Task<bool> UpdateAsync(StockAlert alert)
    {
        try
        {
            _context.StockAlerts.Update(alert);
            return await _context.SaveChangesAsync() > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DeleteAsync(Guid alertId)
    {
        try
        {
            var alert = await _context.StockAlerts.FindAsync(alertId);
            if (alert == null) return false;
            _context.StockAlerts.Remove(alert);
            return await _context.SaveChangesAsync() > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<StockAlert> GetByIdAsync(Guid alertId)
    {
        return await _context.StockAlerts
            .Include(a => a.Location)
            .FirstOrDefaultAsync(a => a.AlertID == alertId);
    }

    public async Task<IEnumerable<StockAlert>> GetByStatusAsync(string status)
    {
        return await _context.StockAlerts
            .Include(a => a.Location)
            .Where(a => a.Status == status)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<StockAlert>> GetActiveAlertsAsync()
    {
        return await _context.StockAlerts
            .Include(a => a.Location)
            .Where(a => a.Status == "Active")
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<StockAlert>> GetByProductAsync(Guid productId)
    {
        return await _context.StockAlerts
            .Include(a => a.Location)
            .Where(a => a.ProductID == productId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<StockAlert>> GetByLocationAsync(int locationId)
    {
        return await _context.StockAlerts
            .Include(a => a.Location)
            .Where(a => a.LocationID == locationId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<StockAlert>> GetByProductAndTypeAsync(Guid productId, string? alertType)
    {
        var query = _context.StockAlerts
            .Include(a => a.Location)
            .Where(a => a.ProductID == productId);

        if (!string.IsNullOrEmpty(alertType))
        {
            query = query.Where(a => a.AlertType == alertType);
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }
}
