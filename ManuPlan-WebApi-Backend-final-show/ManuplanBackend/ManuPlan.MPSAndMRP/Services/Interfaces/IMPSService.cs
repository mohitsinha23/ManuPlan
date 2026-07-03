using ManuPlan.MPSAndMRP.DTOs;

namespace ManuPlan.MPSAndMRP.Services.Interfaces
{
    public interface IMPSService
    {
        Task<IEnumerable<MPSResponseDTO>> GetAllAsync();
        Task<MPSResponseDTO> GetByIdAsync(Guid id);
        Task<MPSResponseDTO> CreateAsync(MPSRequestDTO dto);
        Task<MPSResponseDTO> UpdateAsync(Guid id, UpdateMPSDTO dto);
        Task<bool> DeleteAsync(Guid id);
    }
}
