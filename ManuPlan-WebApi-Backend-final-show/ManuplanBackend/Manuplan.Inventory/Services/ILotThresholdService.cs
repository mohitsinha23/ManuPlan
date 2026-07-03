using ManuPlan.Inventory.Models;

namespace ManuPlan.Inventory.Services;

public interface ILotThresholdService
{
    Task<LotThresholdDto> CreateAsync(CreateLotThresholdDto dto);
    Task<LotThresholdDto?> UpdateAsync(int thresholdId, UpdateLotThresholdDto dto);
    Task<bool> DeleteAsync(int thresholdId);
    Task<LotThresholdDto?> GetByIdAsync(int thresholdId);
    Task<LotThresholdDto?> GetByProductAndLotAsync(Guid productId, int locationId, string lotBatch);
    Task<IEnumerable<LotThresholdDto>> GetAllAsync();
    Task<IEnumerable<LotThresholdDto>> GetActiveThresholdsAsync();
    Task<IEnumerable<LotThresholdDto>> GetByLocationAsync(int locationId);
    Task<IEnumerable<LotThresholdDto>> GetByProductAsync(Guid productId);
}
