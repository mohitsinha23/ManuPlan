using Microsoft.EntityFrameworkCore;
using ManuPlan.WorkExecution.Data;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Models;
using ManuPlan.WorkExecution.Repositories.Interfaces;

namespace ManuPlan.WorkExecution.Repositories
    .Implementations
{
    public class WorkOrderRepository
        : IWorkOrderRepository
    {
        private readonly WorkExecutionDbContext _context;

        public WorkOrderRepository(
            WorkExecutionDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<WorkOrder>> GetAllAsync()
        {
            return await _context.WorkOrders.Include(w => w.Operations).AsNoTracking().OrderByDescending(w => w.CreatedAt).ToListAsync();
        }

        public async Task<WorkOrder> GetByIdAsync(Guid id)
        {
            return await _context.WorkOrders
                .Include(w => w.Operations)
                .FirstOrDefaultAsync(
                    w => w.WOID == id);
        }

        public async Task<WorkOrder> CreateAsync(
            WorkOrder workOrder)
        {
            _context.WorkOrders.Add(workOrder);
            await _context.SaveChangesAsync();
            return workOrder;
        }

        public async Task<WorkOrder> UpdateAsync(
            WorkOrder workOrder)
        {
            _context.WorkOrders.Update(workOrder);
            await _context.SaveChangesAsync();
            return workOrder;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var workOrder = await _context.WorkOrders
                .FirstOrDefaultAsync(
                    w => w.WOID == id);

            if (workOrder == null) return false;

            _context.WorkOrders.Remove(workOrder);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<WorkOrder>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to)
        {
            var query = _context.WorkOrders.AsNoTracking()
                .Where(w => w.CreatedAt >= from && w.CreatedAt <= to);

            if (productId.HasValue)
                query = query.Where(w => w.ProductID == productId.Value);

            return await query.OrderByDescending(w => w.CreatedAt).ToListAsync();
        }
    }
}