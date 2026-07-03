using ManuPlan.WorkExecution.DTOs;

namespace ManuPlan.WorkExecution.Services.Interfaces
{
    public interface IWorkOperationService
    {
        Task<IEnumerable<WorkOperationResponseDTO>> GetByWorkOrderAsync(Guid woid);

        Task<IEnumerable<WorkOperationResponseDTO>> GetByAssignedOperatorAsync(Guid operatorId);

        Task<WorkOperationResponseDTO> GetByIdAsync(
            Guid id);

        Task<WorkOperationResponseDTO> CreateAsync(
            WorkOperationRequestDTO dto);

        Task<WorkOperationResponseDTO> UpdateStatusAsync(
            Guid id, UpdateWorkOperationStatusDTO dto);

        Task HoldByWorkCenterAsync(Guid workCenterId);
    }
}