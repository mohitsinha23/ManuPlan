using ManuPlan.ProductBOM.DTOs;

namespace ManuPlan.ProductBOM.Services.Interfaces
{
    public interface IRoutingService
    {
        Task<IEnumerable<RoutingResponseDto>> GetAllRoutingsAsync();
        Task<RoutingResponseDto?> GetRoutingByIdAsync(Guid id);
        Task<IEnumerable<RoutingResponseDto>> GetRoutingsByProductIdAsync(Guid productId);
        Task AddRoutingAsync(CreateRoutingDto dto);
        Task UpdateRoutingAsync(Guid id, CreateRoutingDto dto);
        Task UpdateRoutingStatusAsync(Guid id, UpdateRoutingStatusDto dto);
        Task DeleteRoutingAsync(Guid id);
    }
}