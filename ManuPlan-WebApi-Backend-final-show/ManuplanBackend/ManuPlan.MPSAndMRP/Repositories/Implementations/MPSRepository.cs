using ManuPlan.MPSAndMRP.Data;
using ManuPlan.MPSAndMRP.Models;
using ManuPlan.MPSAndMRP.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.MPSAndMRP.Repositories.Implementations
{
    public class MPSRepository : IMPSRepository
    {
        private readonly MpsAndMrpDbContext _context;

        public MPSRepository(MpsAndMrpDbContext context)
        {
            _context = context;
        }

        public async Task<MPS> CreateAsync(MPS mps)
        {
            _context.MPS.Add(mps);
            await _context.SaveChangesAsync();
            return mps;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var mps = await _context.MPS.FirstOrDefaultAsync(m => m.MPSID == id);

            if (mps == null) return false;

            _context.MPS.Remove(mps);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<MPS>> GetAllAsync()
        {
            return await _context.MPS.AsNoTracking().OrderByDescending(m => m.CreatedAt).ToListAsync();
        }

        public async Task<MPS> GetByIdAsync(Guid id)
        {
            return await _context.MPS.FirstOrDefaultAsync(m => m.MPSID == id);
        }

        public async Task<MPS> GetByProductAndPeriodAsync(Guid productId, DateTime periodStart, DateTime periodEnd)
        {
            return await _context.MPS
                            .FirstOrDefaultAsync(m =>
                                m.ProductID == productId &&
                                m.PeriodStart == periodStart &&
                                m.PeriodEnd == periodEnd);
        }

        public async Task<MPS>GetLatestByProductIdAsync(Guid productId)
        {
            return await _context.MPS
                .AsNoTracking()
                .Where(m =>
                    m.ProductID == productId)
                .OrderByDescending(
                    m => m.PeriodStart)
                .FirstOrDefaultAsync();
        }

        public async Task<MPS> UpdateAsync(MPS mps)
        {
            _context.MPS.Update(mps);
            await _context.SaveChangesAsync();
            return mps;
        }
    }
}
