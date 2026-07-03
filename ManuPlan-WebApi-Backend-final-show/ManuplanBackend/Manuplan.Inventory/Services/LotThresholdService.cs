using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Repositories;

namespace ManuPlan.Inventory.Services;

public class LotThresholdService : ILotThresholdService
{
    private readonly ILotThresholdRepository _repository;

    public LotThresholdService(ILotThresholdRepository repository)
    {
        _repository = repository;
    }

    public async Task<LotThresholdDto> CreateAsync(CreateLotThresholdDto dto)
    {
        var threshold = new LotThreshold
        {
            ProductID = dto.ProductID,
            LocationID = dto.LocationID,
            LotBatch = dto.LotBatch,
            ThresholdQuantity = dto.ThresholdQuantity,
            IsActive = true,
            CreatedBy = dto.CreatedBy,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await _repository.CreateAsync(threshold);
        return MapToDto(threshold);
    }

    public async Task<LotThresholdDto?> UpdateAsync(int thresholdId, UpdateLotThresholdDto dto)
    {
        var threshold = await _repository.GetByIdAsync(thresholdId);
        if (threshold is null) return null;

        threshold.ThresholdQuantity = dto.ThresholdQuantity;
        threshold.IsActive = dto.IsActive;
        threshold.UpdatedAt = DateTimeOffset.UtcNow;

        await _repository.UpdateAsync(threshold);
        return MapToDto(threshold);
    }

    public async Task<bool> DeleteAsync(int thresholdId)
    {
        return await _repository.DeleteAsync(thresholdId);
    }

    public async Task<LotThresholdDto?> GetByIdAsync(int thresholdId)
    {
        var threshold = await _repository.GetByIdAsync(thresholdId);
        return threshold is null ? null : MapToDto(threshold);
    }

    public async Task<LotThresholdDto?> GetByProductAndLotAsync(Guid productId, int locationId, string lotBatch)
    {
        var threshold = await _repository.GetByProductAndLotAsync(productId, locationId, lotBatch);
        return threshold is null ? null : MapToDto(threshold);
    }

    public async Task<IEnumerable<LotThresholdDto>> GetAllAsync()
    {
        var thresholds = await _repository.GetAllAsync();
        return thresholds.Select(MapToDto);
    }

    public async Task<IEnumerable<LotThresholdDto>> GetActiveThresholdsAsync()
    {
        var thresholds = await _repository.GetActiveThresholdsAsync();
        return thresholds.Select(MapToDto);
    }

    public async Task<IEnumerable<LotThresholdDto>> GetByLocationAsync(int locationId)
    {
        var thresholds = await _repository.GetAllAsync();
        return thresholds
            .Where(t => t.LocationID == locationId)
            .Select(MapToDto);
    }

    public async Task<IEnumerable<LotThresholdDto>> GetByProductAsync(Guid productId)
    {
        var thresholds = await _repository.GetAllAsync();
        return thresholds
            .Where(t => t.ProductID == productId)
            .Select(MapToDto);
    }

    private LotThresholdDto MapToDto(LotThreshold threshold)
    {
        return new LotThresholdDto
        {
            ThresholdID = threshold.ThresholdID,
            ProductID = threshold.ProductID,
            LocationID = threshold.LocationID,
            LocationName = threshold.Location?.Name ?? string.Empty,
            LotBatch = threshold.LotBatch,
            ThresholdQuantity = threshold.ThresholdQuantity,
            IsActive = threshold.IsActive,
            CreatedBy = threshold.CreatedBy,
            CreatedAt = threshold.CreatedAt,
            UpdatedAt = threshold.UpdatedAt
        };
    }
}
