using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Models;

namespace ManuPlan.MPSAndMRP.Repositories.Interfaces
{
    public interface IMPSRepository
    {
        Task<IEnumerable<MPS>> GetAllAsync();
        Task<MPS> GetByIdAsync(Guid id);
        Task<MPS> CreateAsync(MPS mps);
        Task<MPS> UpdateAsync(MPS mps);
        Task<bool> DeleteAsync(Guid id);

        Task<MPS> GetByProductAndPeriodAsync(Guid productId, DateTime periodStart, DateTime periodEnd);

        Task<MPS> GetLatestByProductIdAsync(Guid productId);
    }
}
