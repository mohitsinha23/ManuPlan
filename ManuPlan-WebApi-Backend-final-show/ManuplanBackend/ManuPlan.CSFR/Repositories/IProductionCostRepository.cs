using ManuPlan.CSFR.Models;

namespace ManuPlan.CSFR.Repositories
{
    public interface IProductionCostRepository
    {
        Task<IEnumerable<ProductionCost>> GetAllAsync(Guid? woid = null);
        Task<ProductionCost?> GetByIdAsync(Guid id);
        Task<ProductionCost?> GetLatestByWorkOrderAsync(Guid woid);
        Task<IEnumerable<ProductionCost>> GetInRangeAsync(DateTime? from, DateTime? to);
        Task AddAsync(ProductionCost entity);
        Task UpdateAsync(ProductionCost entity);
        Task<bool> DeleteAsync(Guid id);
    }
}
