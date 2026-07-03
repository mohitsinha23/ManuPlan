using ManuPlan.CapacityPlanning.DTOs;

namespace ManuPlan.CapacityPlanning.Services.Interfaces
{
    public interface IResourceAllocationService
    {
        Task<IEnumerable<ResourceAllocationResponseDTO>> GetByWorkCenterAsync(Guid workCenterId);

        Task<ResourceAllocationResponseDTO>
            GetByIdAsync(Guid id);

        Task<ResourceAllocationResponseDTO> CreateAsync(
            ResourceAllocationRequestDTO dto);

        Task<ResourceAllocationResponseDTO>
            UpdateStatusAsync(
                Guid id,
                UpdateAllocationStatusDTO dto);

        Task<bool> DeleteAsync(Guid id);
    }
}
