using ManuPlan.WorkExecution.Data;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Models;
using ManuPlan.WorkExecution.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.WorkExecution.Repositories.Implementations
{
    public class ProductionLogRepository : IProductionLogRepository
    {
        private readonly WorkExecutionDbContext _context;

        public ProductionLogRepository(WorkExecutionDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ProductionLog>> GetAllAsync()
        {
            return await _context.ProductionLogs.AsNoTracking().OrderByDescending(l => l.Timestamp).ToListAsync();
        }

        public async Task<ProductionLog> CreateAsync(ProductionLog log)
        {
            _context.ProductionLogs.Add(log);
            await _context.SaveChangesAsync();
            return log;
        }

        public async Task<IEnumerable<ProductionLog>> GetByOperationAsync(Guid opId)
        {
            return await _context.ProductionLogs.AsNoTracking().Where(l => l.OpID == opId).OrderByDescending(l => l.Timestamp).ToListAsync();
        }

        public async Task<IEnumerable<ProductionLog>> GetByWorkOrderAsync(Guid woid)
        {
            return await _context.ProductionLogs.AsNoTracking().Where(l => l.WOID == woid).OrderByDescending(l => l.Timestamp).ToListAsync();
        }

        public async Task<IEnumerable<ProductionLog>> GetByDateRangeAsync(Guid? productId, DateTime from, DateTime to)
        {
            var query = _context.ProductionLogs.AsNoTracking()
                .Join(_context.WorkOrders.AsNoTracking(),
                    log => log.WOID,
                    wo => wo.WOID,
                    (log, wo) => new { log, wo })
                .Where(x => x.log.Timestamp >= from && x.log.Timestamp <= to);

            if (productId.HasValue)
                query = query.Where(x => x.wo.ProductID == productId.Value);

            return await query
                .Select(x => x.log)
                .OrderByDescending(l => l.Timestamp)
                .ToListAsync();
        }
    }
}
