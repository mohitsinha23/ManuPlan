using ManuPlan.ProductBOM.DTOs;

namespace ManuPlan.ProductBOM.Services.Interfaces
{
    public interface IBOMService
    {
        Task<IEnumerable<BOMResponseDto>> GetAllBOMsAsync();
        Task<BOMResponseDto?> GetBOMByIdAsync(Guid id);
        Task<IEnumerable<BOMResponseDto>> GetBOMsByProductIdAsync(Guid productId);
        Task AddBOMAsync(CreateBOMDto dto);
        Task UpdateBOMAsync(Guid id, CreateBOMDto dto);
        Task UpdateBOMStatusAsync(Guid id, UpdateBOMStatusDto dto);
        Task DeleteBOMAsync(Guid id);

        // Multi-level recursive BOM explosion.
        // Walks the BOM tree from the given root product, aggregating
        // raw material requirements at the leaf level and intermediate
        // components for WO generation. Includes cycle detection.
        Task<BOMExplosionResultDto> ExplodeBOMAsync(Guid productId, decimal qty);
    }
}