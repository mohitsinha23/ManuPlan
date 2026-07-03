using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Models;

namespace ManuPlan.MPSAndMRP.Repositories.Interfaces
{
    public interface IMRPRunRepository
    {
        Task<IEnumerable<MRPRun>> GetAllAsync();
        Task<MRPRun> GetByIdAsync(Guid id);
        Task<MRPRun> CreateAsync(MRPRun mrpRun);
        Task<MRPRun> UpdateAsync(MRPRun mrpRun);
    }
}
