using ManuPlan.WorkExecution.DTOs;

namespace ManuPlan.WorkExecution.Services.Interfaces
{
    public interface IWorkOrderService
    {
        Task<IEnumerable<WorkOrderResponseDTO>> GetAllAsync();

        Task<IEnumerable<WorkOrderResponseDTO>> GetByAssignedOperatorAsync(Guid operatorId);

        Task<WorkOrderResponseDTO> GetByIdAsync(Guid id);

        Task<WorkOrderResponseDTO> CreateAsync(
            WorkOrderRequestDTO dto);

        Task<WorkOrderResponseDTO> UpdateAsync(
            Guid id, UpdateWorkOrderDTO dto);

        Task<WorkOrderResponseDTO> UpdateStatusAsync(
            Guid id, UpdateWorkOrderStatusDTO dto);

        Task<bool> DeleteAsync(Guid id);
    }
}