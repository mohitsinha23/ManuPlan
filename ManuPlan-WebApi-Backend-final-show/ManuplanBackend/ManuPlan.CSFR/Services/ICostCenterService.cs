using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Enums;
using ManuPlan.CSFR.Models;

namespace ManuPlan.CSFR.Services
{
    public interface ICostCenterService
    {
        Task<IEnumerable<CostCenter>> GetAllAsync(EntityStatus? status = null);
        Task<CostCenter?> GetByIdAsync(Guid id);
        Task<CostCenter> CreateAsync(CostCenterCreateDto dto);
        Task<bool> UpdateAsync(Guid id, CostCenterUpdateDto dto);
        Task<bool> DeleteAsync(Guid id);
    }
}
