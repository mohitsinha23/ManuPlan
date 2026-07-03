using Microsoft.EntityFrameworkCore;
using ManuPlan.CapacityPlanning.Data;
using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Models;
using ManuPlan.CapacityPlanning.Repositories
    .Interfaces;

namespace ManuPlan.CapacityPlanning.Repositories
    .Implementations
{
    public class WorkCenterRepository
        : IWorkCenterRepository
    {
        private readonly CapacityDbContext _context;

        public WorkCenterRepository(
            CapacityDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<WorkCenter>> GetAllAsync()
        {
            return await _context.WorkCenters.AsNoTracking().OrderBy(w => w.Name).ToListAsync();
        }

        public async Task<WorkCenter> GetByIdAsync(
            Guid id)
        {
            return await _context.WorkCenters
                .FirstOrDefaultAsync(
                    w => w.WorkCenterID == id);
        }

        public async Task<bool> IsNameExistsAsync(
            string name, Guid? excludeId = null)
        {
            var query = _context.WorkCenters
                .Where(w => w.Name.ToLower()
                    == name.ToLower());

            if (excludeId.HasValue)
                query = query.Where(
                    w => w.WorkCenterID != excludeId);

            return await query.AnyAsync();
        }

        public async Task<WorkCenter> CreateAsync(
            WorkCenter workCenter)
        {
            _context.WorkCenters.Add(workCenter);
            await _context.SaveChangesAsync();
            return workCenter;
        }

        public async Task<WorkCenter> UpdateAsync(
            WorkCenter workCenter)
        {
            _context.WorkCenters.Update(workCenter);
            await _context.SaveChangesAsync();
            return workCenter;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var workCenter = await _context.WorkCenters
                .FirstOrDefaultAsync(
                    w => w.WorkCenterID == id);

            if (workCenter == null) return false;

            _context.WorkCenters.Remove(workCenter);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}