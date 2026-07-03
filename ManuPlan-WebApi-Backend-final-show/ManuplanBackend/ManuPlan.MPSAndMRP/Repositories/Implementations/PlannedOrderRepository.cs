using ManuPlan.MPSAndMRP.Data;
using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Models;
using ManuPlan.MPSAndMRP.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.MPSAndMRP.Repositories.Implementations
{
    public class PlannedOrderRepository : IPlannedOrderRepository
    {
        private readonly MpsAndMrpDbContext _context;

        public PlannedOrderRepository(MpsAndMrpDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<PlannedOrder>> CreateAsync(List<PlannedOrder> orders)
        {
            await _context.PlannedOrder.AddRangeAsync(orders);
            await _context.SaveChangesAsync();
            return orders;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var order = await _context.PlannedOrder.FirstOrDefaultAsync(p => p.PlanID == id);

            if (order == null) return false;

            _context.PlannedOrder.Remove(order);
            await _context.SaveChangesAsync() ;
            return true;
        }

        public async Task<IEnumerable<PlannedOrder>> GetAllAsync()
        {
            return await _context.PlannedOrder.AsNoTracking().OrderByDescending(p => p.RequiredDate).ToListAsync();
        }

        public async Task<PlannedOrder> GetByIdAsync(Guid id)
        {
            return await _context.PlannedOrder.FirstOrDefaultAsync(p => p.PlanID == id);
        }

        public async Task<IEnumerable<PlannedOrder>> GetByRunIdAsync(Guid runId)
        {
            return await _context.PlannedOrder.AsNoTracking().Where(p => p.RunID == runId).OrderByDescending(p => p.RequiredDate).ToListAsync();
        }

        public async Task<PlannedOrder> UpdateAsync(PlannedOrder order)
        {
            _context.PlannedOrder.Update(order);
            await _context.SaveChangesAsync();
            return order;
        }
    }
}
