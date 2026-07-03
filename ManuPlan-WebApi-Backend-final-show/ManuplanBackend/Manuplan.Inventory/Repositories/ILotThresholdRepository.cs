using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public interface ILotThresholdRepository
{
    Task<bool> CreateAsync(LotThreshold threshold);
    Task<bool> UpdateAsync(LotThreshold threshold);
    Task<bool> DeleteAsync(int thresholdId);
    Task<LotThreshold> GetByIdAsync(int thresholdId);
    Task<LotThreshold> GetByProductAndLotAsync(Guid productId, int locationId, string lotBatch);
    Task<IEnumerable<LotThreshold>> GetAllAsync();
    Task<IEnumerable<LotThreshold>> GetActiveThresholdsAsync();
}
