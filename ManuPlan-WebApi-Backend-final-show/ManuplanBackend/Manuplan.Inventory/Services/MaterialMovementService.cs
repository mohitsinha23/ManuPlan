// ============================================================
// Services/MaterialMovementService.cs — Movement Business Logic
// ============================================================
// Two important business rules owned by this service:
//   1. Status is ALWAYS set to Posted on create — the caller
//      cannot set any other status when creating a movement.
//   2. PerformedAt defaults to UtcNow if the caller didn't
//      provide it (useful for real-time recording).
//
// ReverseAsync just delegates to the repository — the actual
// status flip happens there.
// ============================================================

using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Enums;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services.Clients;

namespace ManuPlan.Inventory.Services;

public class MaterialMovementService : IMaterialMovementService
{
    private readonly IMaterialMovementRepository _repository;
    private readonly IAuditService _audit;
    private readonly IStockAlertService _stockAlertService;

    public MaterialMovementService(
        IMaterialMovementRepository repository,
        IAuditService audit,
        IStockAlertService stockAlertService)
    {
        _repository = repository;
        _audit = audit;
        _stockAlertService = stockAlertService;
    }

    public async Task<IEnumerable<MaterialMovementDto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        return items.Select(MapToDto);
    }

    public async Task<MaterialMovementDto?> GetByIdAsync(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item is null ? null : MapToDto(item);
    }

    // Core traceability feature: returns ALL movements (posted and reversed) for a lot/batch.
    public async Task<IEnumerable<MaterialMovementDto>> GetByLotBatchAsync(string lotBatch)
    {
        var items = await _repository.GetByLotBatchAsync(lotBatch);
        return items.Select(MapToDto);
    }

    public async Task<MaterialMovementDto> CreateAsync(CreateMaterialMovementDto dto)
    {
        var movement = new MaterialMovement
        {
            ProductID = dto.ProductID,
            FromLocationID = dto.FromLocationID,
            ToLocationID = dto.ToLocationID,
            LotBatch = dto.LotBatch,
            Quantity = dto.Quantity,
            PerformedByFK = dto.PerformedByFK,
            PerformedAt = dto.PerformedAt ?? DateTimeOffset.UtcNow,
            Reason = dto.Reason,
            ReferenceID = dto.ReferenceID,
            Status = MaterialMovementStatus.Posted
        };
        var created = await _repository.CreateAsync(movement);
        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.MaterialMovement,
            created.MoveID.ToString(),
            new { created.ProductID, created.FromLocationID, created.ToLocationID, created.Quantity, created.LotBatch });

        if (created.ToLocationID.HasValue)
        {
            try
            {
                await _stockAlertService.UpdateAlertCurrentStockAsync(
                    created.ProductID,
                    created.LotBatch,
                    created.ToLocationID.Value,
                    created.Quantity);
            }
            catch (Exception ex)
            {
                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.MaterialMovement,
                    created.MoveID.ToString(),
                    new { action = "StockAlertUpdateFailed", reason = ex.Message });
            }
        }

        return MapToDto(created);
    }

    public Task<bool> ExistsForWOAsync(Guid woid)
        => _repository.ExistsForWOAsync(woid);

    // Passes the reverse request to the repository. Returns null if movement not found or already reversed.
    public async Task<MaterialMovementDto?> ReverseAsync(int id)
    {
        var reversed = await _repository.ReverseAsync(id);
        if (reversed is not null)
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.MaterialMovement,
                id.ToString(),
                new { id, action = "Reversed" });
        return reversed is null ? null : MapToDto(reversed);
    }

    // FromLocation and ToLocation are nullable (GoodsReceipt has no "from", etc.).
    private static MaterialMovementDto MapToDto(MaterialMovement movement) => new()
    {
        MoveID = movement.MoveID,
        ProductID = movement.ProductID,
        FromLocationID = movement.FromLocationID,
        FromLocationName = movement.FromLocation?.Name, // Null if no source location
        ToLocationID = movement.ToLocationID,
        ToLocationName = movement.ToLocation?.Name,     // Null if no destination location
        LotBatch = movement.LotBatch,
        Quantity = movement.Quantity,
        PerformedByFK = movement.PerformedByFK,
        PerformedAt = movement.PerformedAt,
        Reason = movement.Reason,
        ReferenceID = movement.ReferenceID,
        Status = movement.Status
    };
}
