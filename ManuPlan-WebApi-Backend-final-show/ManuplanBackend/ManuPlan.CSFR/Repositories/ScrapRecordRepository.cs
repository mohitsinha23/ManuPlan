using ManuPlan.CSFR.Data;
using ManuPlan.CSFR.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.CSFR.Repositories
{
    public class ScrapRecordRepository : IScrapRecordRepository
    {
        private readonly ManuPlanDbContext _context;

        public ScrapRecordRepository(ManuPlanDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ScrapRecord>> GetAllAsync(Guid? woid = null, Guid? productId = null, DateTime? from = null, DateTime? to = null)
        {
            var query = _context.ScrapRecords.AsQueryable();
            if (woid.HasValue) query = query.Where(s => s.WOID == woid.Value);
            if (productId.HasValue) query = query.Where(s => s.ProductID == productId.Value);
            if (from.HasValue) query = query.Where(s => s.RecordedAt >= from.Value);
            if (to.HasValue) query = query.Where(s => s.RecordedAt <= to.Value);
            return await query.OrderByDescending(s => s.RecordedAt).ToListAsync();
        }

        public async Task<ScrapRecord?> GetByIdAsync(Guid id)
        {
            return await _context.ScrapRecords.FindAsync(id);
        }

        public async Task<decimal> GetTotalScrapCostAsync(Guid? woid = null, DateTime? from = null, DateTime? to = null)
        {
            var query = _context.ScrapRecords.AsQueryable();
            if (woid.HasValue) query = query.Where(s => s.WOID == woid.Value);
            if (from.HasValue) query = query.Where(s => s.RecordedAt >= from.Value);
            if (to.HasValue) query = query.Where(s => s.RecordedAt <= to.Value);
            return await query.SumAsync(s => (decimal?)s.CostImpact) ?? 0m;
        }

        public async Task AddAsync(ScrapRecord entity)
        {
            await _context.ScrapRecords.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(ScrapRecord entity)
        {
            _context.ScrapRecords.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var entity = await _context.ScrapRecords.FindAsync(id);
            if (entity is null) return false;
            _context.ScrapRecords.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
