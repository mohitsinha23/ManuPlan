using Microsoft.EntityFrameworkCore;
using ManuPlan.CapacityPlanning.Data;
using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Enums;
using ManuPlan.CapacityPlanning.Models;
using ManuPlan.CapacityPlanning.Repositories
    .Interfaces;

namespace ManuPlan.CapacityPlanning.Repositories
    .Implementations
{
    public class ResourceAllocationRepository
        : IResourceAllocationRepository
    {
        private readonly CapacityDbContext _context;

        public ResourceAllocationRepository(
            CapacityDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ResourceAllocation>> GetByWorkCenterAsync(Guid workCenterId)
        {
            return await _context.ResourceAllocations.AsNoTracking()
                .Include(a => a.WorkCenter)
                .Where(a => a.WorkCenterID == workCenterId)
                .OrderBy(a => a.StartAt)
                .ToListAsync();
        }

        public async Task<ResourceAllocation>
            GetByIdAsync(Guid id)
        {
            return await _context.ResourceAllocations
                .Include(a => a.WorkCenter)
                .FirstOrDefaultAsync(
                    a => a.AllocID == id);
        }

        public async Task<bool> HasConflictAsync(
            Guid workCenterId,
            DateTime startAt,
            DateTime endAt,
            Guid? excludeId = null)
        {
            var query = _context.ResourceAllocations
                .Where(a =>
                    a.WorkCenterID == workCenterId

                    && a.Status !=
                        AllocationStatus.Cancelled

                    && a.Status !=
                        AllocationStatus.Completed

                    && a.StartAt < endAt
                    && a.EndAt > startAt);

            if (excludeId.HasValue)
                query = query.Where(
                    a => a.AllocID != excludeId);

            return await query.AnyAsync();
        }

        public async Task<ResourceAllocation>
            CreateAsync(ResourceAllocation allocation)
        {
            _context.ResourceAllocations
                .Add(allocation);
            await _context.SaveChangesAsync();
            return allocation;
        }

        public async Task<ResourceAllocation>
            UpdateAsync(ResourceAllocation allocation)
        {
            _context.ResourceAllocations
                .Update(allocation);
            await _context.SaveChangesAsync();
            return allocation;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var allocation = await _context
                .ResourceAllocations
                .FirstOrDefaultAsync(
                    a => a.AllocID == id);

            if (allocation == null) return false;

            _context.ResourceAllocations
                .Remove(allocation);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}