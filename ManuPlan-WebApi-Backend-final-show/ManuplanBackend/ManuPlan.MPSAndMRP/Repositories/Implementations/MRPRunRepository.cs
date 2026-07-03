using ManuPlan.MPSAndMRP.Data;
using ManuPlan.MPSAndMRP.Models;
using ManuPlan.MPSAndMRP.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.MPSAndMRP.Repositories.Implementations
{
    public class MRPRunRepository : IMRPRunRepository
    {

        private readonly MpsAndMrpDbContext _context;

        public MRPRunRepository(MpsAndMrpDbContext context)
        {
            _context = context;
        }

        public async Task<MRPRun> CreateAsync(MRPRun mrpRun)
        {
            _context.MRPRun.Add(mrpRun);
            await _context.SaveChangesAsync();
            return mrpRun;
        }

        public async Task<IEnumerable<MRPRun>> GetAllAsync()
        {
            return await _context.MRPRun.AsNoTracking().OrderByDescending(r => r.RunDate).ToListAsync();
        }

        public async Task<MRPRun> GetByIdAsync(Guid id)
        {
            return await _context.MRPRun
                .Include(r => r.PlannedOrders)
                .FirstOrDefaultAsync(r => r.RunID == id);
        }

        public async Task<MRPRun> UpdateAsync(MRPRun mrpRun)
        {
            _context.MRPRun.Update(mrpRun);
            await _context.SaveChangesAsync();
            return mrpRun;
        }
    }
}
