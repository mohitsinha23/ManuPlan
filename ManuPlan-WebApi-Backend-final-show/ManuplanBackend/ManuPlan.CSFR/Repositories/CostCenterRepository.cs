using ManuPlan.CSFR.Data;
using ManuPlan.CSFR.Enums;
using ManuPlan.CSFR.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.CSFR.Repositories
{
    public class CostCenterRepository : ICostCenterRepository
    {
        private readonly ManuPlanDbContext _context;

        public CostCenterRepository(ManuPlanDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<CostCenter>> GetAllAsync(EntityStatus? status = null)
        {
            var query = _context.CostCenters.AsQueryable();
            if (status.HasValue)
            {
                query = query.Where(c => c.Status == status.Value);
            }
            return await query.OrderBy(c => c.Name).ToListAsync();
        }

        public async Task<CostCenter?> GetByIdAsync(Guid id)
        {
            return await _context.CostCenters.FindAsync(id);
        }

        public async Task<CostCenter?> GetByGLAccountAsync(string glAccount)
        {
            return await _context.CostCenters
                .FirstOrDefaultAsync(c => c.GLAccount == glAccount);
        }

        public async Task AddAsync(CostCenter entity)
        {
            await _context.CostCenters.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(CostCenter entity)
        {
            _context.CostCenters.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var entity = await _context.CostCenters.FindAsync(id);
            if (entity is null) return false;
            _context.CostCenters.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
