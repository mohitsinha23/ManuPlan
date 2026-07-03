using ManuPlan.MPSAndMRP.DTOs;

namespace ManuPlan.MPSAndMRP.Services.Interfaces
{
    public interface IPlannedOrderService
    {
        Task<IEnumerable<PlannedOrderResponseDTO>> GetAllAsync();

        Task<PlannedOrderResponseDTO> GetByIdAsync(Guid id);

        Task<IEnumerable<PlannedOrderResponseDTO>> GetByRunIdAsync(Guid runId);

        Task<PlannedOrderResponseDTO> UpdateStatusAsync(Guid id, UpdatePlannedOrderDTO dto);

        Task<bool> DeleteAsync(Guid id);
    }
}
