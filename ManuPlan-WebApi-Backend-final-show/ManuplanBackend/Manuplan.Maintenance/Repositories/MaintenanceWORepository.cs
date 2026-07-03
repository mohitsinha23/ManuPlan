using Microsoft.EntityFrameworkCore;
using ManuPlan.Maintenance.Data;
using ManuPlan.Maintenance.Enums;

namespace ManuPlan.Maintenance.Repositories;

public class MaintenanceWORepository : IMaintenanceWORepository
{
    private readonly AppDbContext _context;

    public MaintenanceWORepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<MaintenanceWO>> GetAllAsync()
    {
        return await _context.MaintenanceWOs
            .Include(w => w.MaintenancePlan)
            .ToListAsync();
    }

    public async Task<MaintenanceWO?> GetByIdAsync(int id)
    {
        return await _context.MaintenanceWOs
            .Include(w => w.MaintenancePlan)
            .FirstOrDefaultAsync(w => w.MWOID == id);
    }

    public async Task<IEnumerable<MaintenanceWO>> GetByPlanAsync(int maintId)
    {
        return await _context.MaintenanceWOs
            .Include(w => w.MaintenancePlan)
            .Where(w => w.MaintID == maintId)
            .ToListAsync();
    }

    public async Task<IEnumerable<MaintenanceWO>> GetByWorkCenterAsync(Guid workCenterId)
    {
        return await _context.MaintenanceWOs
            .Include(w => w.MaintenancePlan)
            .Where(w => w.WorkCenterID == workCenterId)
            .ToListAsync();
    }

    public async Task<IEnumerable<MaintenanceWO>> GetBreakdownsAsync()
    {
        return await _context.MaintenanceWOs
            .Include(w => w.MaintenancePlan)
            .Where(w => w.MaintID == null)
            .ToListAsync();
    }

    public async Task<MaintenanceWO> CreateAsync(MaintenanceWO wo)
    {
        _context.MaintenanceWOs.Add(wo);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(wo.MWOID) ?? wo;
    }

    public async Task<MaintenanceWO> UpdateAsync(MaintenanceWO wo)
    {
        _context.MaintenanceWOs.Update(wo);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(wo.MWOID) ?? wo;
    }

    public async Task<MaintenanceWO?> CompleteAsync(int id)
    {
        var wo = await _context.MaintenanceWOs.FindAsync(id);
        if (wo is null || wo.Status == MaintenanceWOStatus.Completed) return null;
        wo.Status = MaintenanceWOStatus.Completed;
        wo.CompletedAt = DateTimeOffset.UtcNow;
        if (wo.StartedAt.HasValue)
            wo.DowntimeMinutes = (int)(wo.CompletedAt.Value - wo.StartedAt.Value).TotalMinutes;
        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }
}
