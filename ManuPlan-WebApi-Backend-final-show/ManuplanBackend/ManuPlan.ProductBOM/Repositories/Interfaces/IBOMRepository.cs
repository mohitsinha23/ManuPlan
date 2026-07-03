using ManuPlan.ProductBOM.Models;

namespace ManuPlan.ProductBOM.Repositories.Interfaces
{
    public interface IBOMRepository
    {
        Task<IEnumerable<BOM>> GetAllAsync();
        Task<BOM?> GetByIdAsync(Guid id);
        Task<IEnumerable<BOM>> GetByProductIdAsync(Guid productId); // ← Add karo
        Task AddAsync(BOM bom);
        Task UpdateAsync(BOM bom);
        Task DeleteAsync(Guid id);
    }
}