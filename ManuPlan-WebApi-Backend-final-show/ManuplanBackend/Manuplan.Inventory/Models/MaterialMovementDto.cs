// ============================================================
// Models/MaterialMovementDto.cs — DTOs for Material Movements
// ============================================================
// Note: there is no UpdateMaterialMovementDto because movements
// are immutable once posted. If you made a mistake, you call the
// PATCH .../reverse endpoint — the service flips Status to Reversed.
// ============================================================

using ManuPlan.Inventory.Enums;

namespace ManuPlan.Inventory.Models;

// Returned by GET endpoints. Includes human-readable location names
// for both source and destination.
public class MaterialMovementDto
{
    public int MoveID { get; set; }
    public Guid ProductID { get; set; }
    public int? FromLocationID { get; set; }
    public string? FromLocationName { get; set; } // Null for GoodsReceipt (no source location)
    public int? ToLocationID { get; set; }
    public string? ToLocationName { get; set; }   // Null for disposal movements (no destination)
    public string LotBatch { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public Guid PerformedByFK { get; set; }
    public DateTimeOffset PerformedAt { get; set; }
    public MaterialMovementReason Reason { get; set; }
    public Guid? ReferenceID { get; set; }         // Optional link to a Work Order or Purchase Order
    public MaterialMovementStatus Status { get; set; } // Posted or Reversed
}

// Sent by caller in POST requests to record a new movement.
// PerformedAt is optional — if not provided, the service defaults to UtcNow.
// Status is NOT here because new movements always start as "Posted" (set by the service).
public class CreateMaterialMovementDto
{
    public Guid ProductID { get; set; }
    public int? FromLocationID { get; set; }
    public int? ToLocationID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public decimal Quantity { get; set; }          // Must be > 0 (validated in the controller)
    public Guid PerformedByFK { get; set; }
    public DateTimeOffset? PerformedAt { get; set; } // Optional; defaults to now if omitted
    public MaterialMovementReason Reason { get; set; }
    public Guid? ReferenceID { get; set; }
}
