using ManuPlan.CSFR.Data;
using ManuPlan.CSFR.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.CSFR.Repositories
{
    public class ProductionCostRepository : IProductionCostRepository
    {
        private readonly ManuPlanDbContext _context;

        public ProductionCostRepository(ManuPlanDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ProductionCost>> GetAllAsync(Guid? woid = null)
        {
            var query = _context.ProductionCosts.AsQueryable();
            if (woid.HasValue)
            {
                query = query.Where(p => p.WOID == woid.Value);
            }
            return await query.OrderByDescending(p => p.CalculatedAt).ToListAsync();
        }

        public async Task<ProductionCost?> GetByIdAsync(Guid id)
        {
            return await _context.ProductionCosts.FindAsync(id);
        }

        public async Task<ProductionCost?> GetLatestByWorkOrderAsync(Guid woid)
        {
            return await _context.ProductionCosts
                .Where(p => p.WOID == woid)
                .OrderByDescending(p => p.CalculatedAt)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<ProductionCost>> GetInRangeAsync(DateTime? from, DateTime? to)
        {
            var query = _context.ProductionCosts.AsQueryable();
            if (from.HasValue) query = query.Where(p => p.CalculatedAt >= from.Value);
            if (to.HasValue) query = query.Where(p => p.CalculatedAt <= to.Value);
            return await query.ToListAsync();
        }

        public async Task AddAsync(ProductionCost entity)
        {
            await _context.ProductionCosts.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(ProductionCost entity)
        {
            _context.ProductionCosts.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var entity = await _context.ProductionCosts.FindAsync(id);
            if (entity is null) return false;
            _context.ProductionCosts.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
