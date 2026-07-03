using ManuPlan.CSFR.Models;

namespace ManuPlan.CSFR.Repositories
{
    public interface IScrapRecordRepository
    {
        Task<IEnumerable<ScrapRecord>> GetAllAsync(Guid? woid = null, Guid? productId = null, DateTime? from = null, DateTime? to = null);
        Task<ScrapRecord?> GetByIdAsync(Guid id);
        Task<decimal> GetTotalScrapCostAsync(Guid? woid = null, DateTime? from = null, DateTime? to = null);
        Task AddAsync(ScrapRecord entity);
        Task UpdateAsync(ScrapRecord entity);
        Task<bool> DeleteAsync(Guid id);
    }
}
