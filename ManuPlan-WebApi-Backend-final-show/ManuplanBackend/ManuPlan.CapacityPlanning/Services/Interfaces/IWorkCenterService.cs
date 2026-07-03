using ManuPlan.CapacityPlanning.DTOs;

namespace ManuPlan.CapacityPlanning.Services.Interfaces
{
    public interface IWorkCenterService
    {
        Task<IEnumerable<WorkCenterResponseDTO>> GetAllAsync();

        Task<WorkCenterResponseDTO> GetByIdAsync(
            Guid id);

        Task<WorkCenterResponseDTO> CreateAsync(
            WorkCenterRequestDTO dto);

        Task<WorkCenterResponseDTO> UpdateAsync(
            Guid id, UpdateWorkCenterDTO dto);

        Task<WorkCenterResponseDTO> UpdateStatusAsync(
            Guid id, UpdateWorkCenterStatusDTO dto);

        Task<bool> DeleteAsync(Guid id);

        Task<IEnumerable<WorkCenterLoadDto>> GetWorkCenterLoadsAsync();
    }
}
