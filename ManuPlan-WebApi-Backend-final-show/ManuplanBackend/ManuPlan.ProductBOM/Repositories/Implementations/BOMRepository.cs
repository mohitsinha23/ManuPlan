using Microsoft.EntityFrameworkCore;
using ManuPlan.ProductBOM.Data;
using ManuPlan.ProductBOM.Models;
using ManuPlan.ProductBOM.Repositories.Interfaces;

namespace ManuPlan.ProductBOM.Repositories.Implementation
{
    public class BOMRepository : IBOMRepository
    {
        private readonly ProductBOMDbContext _context;

        public BOMRepository(ProductBOMDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<BOM>> GetAllAsync()
        {
            return await _context.BOMs
                .Include(b => b.Product)  // Product data bhi fetch karo
                .Where(b => !b.IsDeleted)
                .ToListAsync();
        }

        public async Task<BOM?> GetByIdAsync(Guid id)
        {
            return await _context.BOMs
                .Include(b => b.Product)  // Product data bhi fetch karo
                .FirstOrDefaultAsync(b => b.BOMID == id && !b.IsDeleted);
        }

        public async Task<IEnumerable<BOM>> GetByProductIdAsync(Guid productId)
        {
            return await _context.BOMs
                .Include(b => b.Product)  // Product data bhi fetch karo
                .Where(b => b.ProductID == productId && !b.IsDeleted)
                .ToListAsync();
        }

        public async Task AddAsync(BOM bom)
        {
            await _context.BOMs.AddAsync(bom);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(BOM bom)
        {
            _context.BOMs.Update(bom);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var bom = await _context.BOMs.FindAsync(id);
            if (bom != null)
            {
                bom.IsDeleted = true;
                bom.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }
    }
}