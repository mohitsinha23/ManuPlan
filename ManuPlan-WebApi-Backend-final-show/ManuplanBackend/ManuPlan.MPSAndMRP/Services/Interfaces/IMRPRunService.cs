using ManuPlan.MPSAndMRP.DTOs;

namespace ManuPlan.MPSAndMRP.Services.Interfaces
{
    public interface IMRPRunService
    {
        Task<IEnumerable<MRPRunResponseDTO>> GetAllAsync();

        Task<MRPRunResponseDTO> GetByIdAsync(Guid id);

        Task<MRPRunResponseDTO> RunMRPAsync(MRPRunRequestDTO dto);
    }
}
