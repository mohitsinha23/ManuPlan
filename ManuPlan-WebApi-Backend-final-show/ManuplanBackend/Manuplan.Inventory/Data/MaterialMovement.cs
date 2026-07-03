// ============================================================
// Data/MaterialMovement.cs — MaterialMovement Entity
// ============================================================
// Records every time material physically moves — whether it's
// issued to a work order, returned, transferred between locations,
// received from a supplier, or adjusted.
//
// This is the core of the Lot Traceability feature: by searching
// movements by LotBatch, you can see exactly where a batch came
// from and everywhere it went.
//
// Key rule: movements are NEVER deleted. If a movement was entered
// by mistake, you "Reverse" it (flip Status to Reversed). This keeps
// a full audit trail.
// ============================================================

using ManuPlan.Inventory.Enums;

namespace ManuPlan.Inventory.Data;

public class MaterialMovement
{
    public int MoveID { get; set; }              // Auto-generated primary key
    public Guid ProductID { get; set; }          // Which product was moved

    // Both are nullable because some movement types only have one side:
    //   GoodsReceipt: no FromLocation (it came from a supplier, not another location)
    //   Scrap/Disposal: no ToLocation (it leaves the system entirely)
    public int? FromLocationID { get; set; }
    public int? ToLocationID { get; set; }

    public string LotBatch { get; set; } = string.Empty; // The lot/batch being moved — key for traceability
    public decimal Quantity { get; set; }        // How much was moved (must be > 0)

    public Guid PerformedByFK { get; set; }      // User ID of who performed the movement
    public DateTimeOffset PerformedAt { get; set; } // When the movement happened (defaults to UtcNow)

    public MaterialMovementReason Reason { get; set; } // WHY material moved (WOIssue, Transfer, etc.)
    public Guid? ReferenceID { get; set; }       // Optional: link to a Work Order, Purchase Order, etc.
    public MaterialMovementStatus Status { get; set; } // Posted = active, Reversed = voided

    // Navigation properties — populated by EF Core when .Include() is used.
    public Location? FromLocation { get; set; }
    public Location? ToLocation { get; set; }
}
