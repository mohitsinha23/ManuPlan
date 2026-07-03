// ============================================================
// Services/InventoryService.cs — Inventory Business Logic
// ============================================================
// Key business rule owned by this service:
//   LastUpdatedAt is always set to UtcNow by the service on
//   every create and update — the caller never sets it directly.
//
// MapToDto reads inventory.Location?.Name — this works because
// the repository always calls .Include(i => i.Location).
// ============================================================

using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services.Clients;

namespace ManuPlan.Inventory.Services;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _repository;
    private readonly IAuditService _audit;
    private readonly IStockAlertService _stockAlertService;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        IInventoryRepository repository,
        IAuditService audit,
        IStockAlertService stockAlertService,
        ILogger<InventoryService> logger)
    {
        _repository = repository;
        _audit = audit;
        _stockAlertService = stockAlertService;
        _logger = logger;
    }

    public async Task<IEnumerable<InventoryDto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        return items.Select(MapToDto);
    }

    public async Task<InventoryDto?> GetByIdAsync(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item is null ? null : MapToDto(item);
    }

    public async Task<IEnumerable<InventoryDto>> GetByLocationAsync(int locationId)
    {
        var items = await _repository.GetByLocationAsync(locationId);
        return items.Select(MapToDto);
    }

    public async Task<IEnumerable<InventoryDto>> GetByProductAsync(Guid productId)
    {
        var items = await _repository.GetByProductAsync(productId);
        return items.Select(MapToDto);
    }

    public async Task<IEnumerable<InventoryDto>> GetReorderAlertsAsync()
    {
        var items = await _repository.GetReorderAlertsAsync();
        return items.Select(MapToDto);
    }

    public async Task<InventoryDto> CreateAsync(CreateInventoryDto dto)
    {
        var inventory = new InventoryRecord
        {
            LocationID = dto.LocationID,
            ProductID = dto.ProductID,
            LotBatch = dto.LotBatch,
            SerialNumber = dto.SerialNumber,
            QuantityOnHand = dto.QuantityOnHand,
            QuantityReserved = dto.QuantityReserved,
            ReorderPoint = dto.ReorderPoint,
            LastUpdatedAt = DateTimeOffset.UtcNow
        };
        var created = await _repository.CreateAsync(inventory);
        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.Inventory,
            created.InventoryID.ToString(),
            new { created.ProductID, created.LocationID, created.QuantityOnHand, created.LotBatch });

        try
        {
            await _stockAlertService.CreateThresholdAlertsAsync(
                created.ProductID,
                created.LocationID,
                created.LotBatch,
                created.QuantityOnHand);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check threshold alerts for inventory {InventoryID}", created.InventoryID);
        }

        return MapToDto(created);
    }

    public async Task<InventoryDto?> UpdateAsync(int id, UpdateInventoryDto dto)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return null;

        var oldQuantity = existing.QuantityOnHand;
        existing.LocationID = dto.LocationID;
        existing.ProductID = dto.ProductID;
        existing.LotBatch = dto.LotBatch;
        existing.SerialNumber = dto.SerialNumber;
        existing.QuantityOnHand = dto.QuantityOnHand;
        existing.QuantityReserved = dto.QuantityReserved;
        existing.ReorderPoint = dto.ReorderPoint;
        existing.LastUpdatedAt = DateTimeOffset.UtcNow;

        var updated = await _repository.UpdateAsync(existing);
        _audit.Log(
            AuditService.Actions.Updated,
            AuditService.Resources.Inventory,
            id.ToString(),
            new { existing.ProductID, existing.LocationID, existing.QuantityOnHand });

        try
        {
            await _stockAlertService.CheckAndResolveAlertsAsync(
                updated.ProductID,
                updated.LotBatch,
                updated.LocationID);

            if (dto.QuantityOnHand < oldQuantity && dto.QuantityOnHand <= 0)
            {
                await _stockAlertService.CreateThresholdAlertsAsync(
                    updated.ProductID,
                    updated.LocationID,
                    updated.LotBatch,
                    updated.QuantityOnHand);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update stock alerts for inventory {InventoryID}", updated.InventoryID);
        }
        return MapToDto(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        _audit.Log(
            AuditService.Actions.Deleted,
            AuditService.Resources.Inventory,
            id.ToString(),
            new { id });
        return await _repository.DeleteAsync(id);
    }

    // inventory.Location?.Name — safe navigation in case Location wasn't loaded (shouldn't happen, but safe).
    private static InventoryDto MapToDto(InventoryRecord inventory) => new()
    {
        InventoryID = inventory.InventoryID,
        LocationID = inventory.LocationID,
        LocationName = inventory.Location?.Name ?? string.Empty,
        ProductID = inventory.ProductID,
        LotBatch = inventory.LotBatch,
        SerialNumber = inventory.SerialNumber,
        QuantityOnHand = inventory.QuantityOnHand,
        QuantityReserved = inventory.QuantityReserved,
        ReorderPoint = inventory.ReorderPoint,
        LastUpdatedAt = inventory.LastUpdatedAt
    };
}
