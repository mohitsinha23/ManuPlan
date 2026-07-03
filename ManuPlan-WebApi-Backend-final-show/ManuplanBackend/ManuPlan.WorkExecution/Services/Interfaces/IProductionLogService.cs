using ManuPlan.WorkExecution.DTOs;

namespace ManuPlan.WorkExecution.Services.Interfaces
{
    public interface IProductionLogService
    {
        Task<IEnumerable<ProductionLogResponseDTO>> GetAllAsync();

        Task<IEnumerable<ProductionLogResponseDTO>> GetByWorkOrderAsync(Guid woid);

        Task<IEnumerable<ProductionLogResponseDTO>> GetByOperationAsync(Guid opId);

        Task<ProductionLogResponseDTO> CreateAsync(ProductionLogRequestDTO dto);
    }
}
