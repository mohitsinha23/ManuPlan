using ManuPlan.CSFR.Enums;
using ManuPlan.CSFR.Models;

namespace ManuPlan.CSFR.Repositories
{
    public interface ICostCenterRepository
    {
        Task<IEnumerable<CostCenter>> GetAllAsync(EntityStatus? status = null);
        Task<CostCenter?> GetByIdAsync(Guid id);
        Task<CostCenter?> GetByGLAccountAsync(string glAccount);
        Task AddAsync(CostCenter entity);
        Task UpdateAsync(CostCenter entity);
        Task<bool> DeleteAsync(Guid id);
    }
}
