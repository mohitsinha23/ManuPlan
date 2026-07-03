using ManuPlan.ProductBOM.Data;
using ManuPlan.ProductBOM.Models;
using ManuPlan.ProductBOM.Repositories.Interfaces;

using Microsoft.EntityFrameworkCore;


namespace ManuPlan.ProductBOM.Repositories.Implementation
{
    public class RoutingRepository : IRoutingRepository
    {
        private readonly ProductBOMDbContext _context;

        public RoutingRepository(ProductBOMDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Routing>> GetAllAsync()
        {
            return await _context.Routings
                .Include(r => r.Product)  // Product data bhi fetch karo
                .Where(r => !r.IsDeleted)
                .ToListAsync();
        }

        public async Task<Routing?> GetByIdAsync(Guid id)
        {
            return await _context.Routings
                .Include(r => r.Product)
                .FirstOrDefaultAsync(r => r.RoutingID == id && !r.IsDeleted);
        }

        public async Task<IEnumerable<Routing>> GetByProductIdAsync(Guid productId)
        {
            return await _context.Routings
                .Include(r => r.Product)
                .Where(r => r.ProductID == productId && !r.IsDeleted)
                .ToListAsync();
        }

        public async Task AddAsync(Routing routing)
        {
            await _context.Routings.AddAsync(routing);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Routing routing)
        {
            _context.Routings.Update(routing);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var routing = await _context.Routings.FindAsync(id);
            if (routing != null)
            {
                routing.IsDeleted = true;
                routing.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }
    }
}