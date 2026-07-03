using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Repositories;

namespace ManuPlan.Inventory.Services;

public class StockAlertService : IStockAlertService
{
    private readonly IStockAlertRepository _repository;
    private readonly ILotThresholdRepository _thresholdRepository;

    public StockAlertService(IStockAlertRepository repository, ILotThresholdRepository thresholdRepository)
    {
        _repository = repository;
        _thresholdRepository = thresholdRepository;
    }

    public async Task<StockAlertDto> CreateAsync(CreateStockAlertDto dto)
    {
        var stillNeeded = Math.Max(
            0,
            dto.RequiredQuantity - dto.CurrentStock);

        var alert = new StockAlert
        {
            AlertID = Guid.NewGuid(),
            ProductID = dto.ProductID,
            LocationID = dto.LocationID,
            LotBatch = dto.LotBatch,
            AlertType = dto.AlertType,
            Status = "Active",
            RequiredQuantity = dto.RequiredQuantity,
            CurrentStock = dto.CurrentStock,
            StillNeeded = stillNeeded,
            SourceReference = dto.SourceReference,
            POLineID = dto.POLineID,
            CreatedAt = DateTimeOffset.UtcNow,
            ResolvedAt = null
        };

        var created = await _repository
            .CreateAsync(alert);

        if (created == null)
        {
            throw new InvalidOperationException(
                $"Failed to create StockAlert " +
                $"for ProductID {dto.ProductID} " +
                $"LocationID {dto.LocationID}. " +
                $"Please verify LocationID exists!");
        }

        return MapToDto(created);
    }

    public async Task<StockAlertDto?> UpdateAsync(Guid alertId, UpdateStockAlertDto dto)
    {
        var alert = await _repository.GetByIdAsync(alertId);
        alert.CurrentStock = dto.CurrentStock;
        alert.Status = dto.Status;
        if (dto.Status == "Resolved")
        {
            alert.ResolvedAt = DateTimeOffset.UtcNow;
        }
        alert.StillNeeded = Math.Max(0, alert.RequiredQuantity - alert.CurrentStock);

        await _repository.UpdateAsync(alert);
        return MapToDto(alert);
    }

    public async Task<bool> DeleteAsync(Guid alertId)
    {
        return await _repository.DeleteAsync(alertId);
    }

    public async Task<StockAlertDto?> GetByIdAsync(Guid alertId)
    {
        var alert = await _repository.GetByIdAsync(alertId);
        return alert is null ? null : MapToDto(alert);
    }

    public async Task<IEnumerable<StockAlertDto>> GetByStatusAsync(string status)
    {
        var alerts = await _repository.GetByStatusAsync(status);
        return alerts.Select(MapToDto);
    }

    public async Task<IEnumerable<StockAlertDto>> GetActiveAlertsAsync()
    {
        var alerts = await _repository.GetActiveAlertsAsync();
        return alerts.Select(MapToDto);
    }

    public async Task<IEnumerable<StockAlertDto>> GetByProductAsync(Guid productId)
    {
        var alerts = await _repository.GetByProductAsync(productId);
        return alerts.Select(MapToDto);
    }

    public async Task<IEnumerable<StockAlertDto>> GetByLocationAsync(int locationId)
    {
        var alerts = await _repository.GetByLocationAsync(locationId);
        return alerts.Select(MapToDto);
    }

    public async Task<IEnumerable<StockAlertDto>> GetByProductAndTypeAsync(Guid productId, string? alertType)
    {
        var alerts = await _repository.GetByProductAndTypeAsync(productId, alertType);
        return alerts.Select(MapToDto);
    }

    public async Task<IEnumerable<StockAlertDto>> GetByProductAndLotAsync(Guid productId, string lotBatch)
    {
        var allAlerts = await _repository.GetByProductAsync(productId);
        return allAlerts
            .Where(a => a.LotBatch == lotBatch && a.Status == "Active")
            .Select(MapToDto);
    }

    public async Task CreateThresholdAlertsAsync(Guid productId, int locationId, string lotBatch, decimal currentStock)
    {
        var threshold = await _thresholdRepository.GetByProductAndLotAsync(productId, locationId, lotBatch);
        if (threshold is null || !threshold.IsActive) return;

        if (currentStock <= threshold.ThresholdQuantity)
        {
            var existingAlert = (await _repository.GetByProductAndTypeAsync(productId, "Threshold"))
                .FirstOrDefault(a => a.LotBatch == lotBatch && a.LocationID == locationId && a.Status == "Active");

            if (existingAlert is null)
            {
                await CreateAsync(new CreateStockAlertDto
                {
                    ProductID = productId,
                    LocationID = locationId,
                    LotBatch = lotBatch,
                    AlertType = "Threshold",
                    RequiredQuantity = threshold.ThresholdQuantity,
                    CurrentStock = currentStock,
                    SourceReference = $"Threshold-{lotBatch}",
                    POLineID = null
                });
            }
        }
    }

    public async Task UpdateAlertCurrentStockAsync(Guid productId, string lotBatch, int locationId, decimal newCurrentStock)
    {
        var alerts = (await _repository.GetByProductAsync(productId))
            .Where(a => a.LotBatch == lotBatch && a.LocationID == locationId && a.Status == "Active")
            .ToList();

        foreach (var alert in alerts)
        {
            await UpdateAsync(alert.AlertID, new UpdateStockAlertDto
            {
                CurrentStock = newCurrentStock,
                Status = alert.Status
            });
        }
    }

    public async Task CheckAndResolveAlertsAsync(Guid productId, string lotBatch, int locationId)
    {
        var alerts = (await _repository.GetByProductAsync(productId))
            .Where(a => a.LotBatch == lotBatch && a.LocationID == locationId && a.Status == "Active")
            .ToList();

        foreach (var alert in alerts)
        {
            if (alert.CurrentStock >= alert.RequiredQuantity)
            {
                await UpdateAsync(alert.AlertID, new UpdateStockAlertDto
                {
                    CurrentStock = alert.CurrentStock,
                    Status = "Resolved"
                });
            }
        }
    }

    private StockAlertDto MapToDto(StockAlert alert)
    {
        return new StockAlertDto
        {
            AlertID = alert.AlertID,
            ProductID = alert.ProductID,
            LocationID = alert.LocationID,
            LocationName = alert.Location?.Name ?? string.Empty,
            LotBatch = alert.LotBatch,
            AlertType = alert.AlertType,
            Status = alert.Status,
            RequiredQuantity = alert.RequiredQuantity,
            CurrentStock = alert.CurrentStock,
            StillNeeded = alert.StillNeeded,
            SourceReference = alert.SourceReference,
            POLineID = alert.POLineID,
            CreatedAt = alert.CreatedAt,
            ResolvedAt = alert.ResolvedAt
        };
    }
}
