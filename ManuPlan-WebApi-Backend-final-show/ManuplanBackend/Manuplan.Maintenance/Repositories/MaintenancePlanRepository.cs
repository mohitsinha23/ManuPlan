using Microsoft.EntityFrameworkCore;
using ManuPlan.Maintenance.Data;
using ManuPlan.Maintenance.Enums;

namespace ManuPlan.Maintenance.Repositories;

public class MaintenancePlanRepository : IMaintenancePlanRepository
{
    private readonly AppDbContext _context;

    public MaintenancePlanRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<MaintenancePlan>> GetAllAsync()
    {
        return await _context.MaintenancePlans
            .Include(p => p.MaintenanceWOs)
            .ToListAsync();
    }

    public async Task<MaintenancePlan?> GetByIdAsync(int id)
    {
        return await _context.MaintenancePlans
            .Include(p => p.MaintenanceWOs)
            .FirstOrDefaultAsync(p => p.MaintID == id);
    }

    public async Task<IEnumerable<MaintenancePlan>> GetByWorkCenterAsync(Guid workCenterId)
    {
        return await _context.MaintenancePlans
            .Include(p => p.MaintenanceWOs)
            .Where(p => p.WorkCenterID == workCenterId)
            .ToListAsync();
    }

    public async Task<IEnumerable<MaintenancePlan>> GetOverdueAsync()
    {
        var now = DateTimeOffset.UtcNow;
        return await _context.MaintenancePlans
            .Include(p => p.MaintenanceWOs)
            .Where(p => p.NextDueAt <= now && p.Status == MaintenancePlanStatus.Active)
            .ToListAsync();
    }

    public async Task<MaintenancePlan> CreateAsync(MaintenancePlan plan)
    {
        _context.MaintenancePlans.Add(plan);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(plan.MaintID) ?? plan;
    }

    public async Task<MaintenancePlan> UpdateAsync(MaintenancePlan plan)
    {
        _context.MaintenancePlans.Update(plan);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(plan.MaintID) ?? plan;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var plan = await _context.MaintenancePlans.FindAsync(id);
        if (plan is null) return false;
        _context.MaintenancePlans.Remove(plan);
        await _context.SaveChangesAsync();
        return true;
    }
}
