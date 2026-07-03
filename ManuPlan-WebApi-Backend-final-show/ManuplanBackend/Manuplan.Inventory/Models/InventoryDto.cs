// ============================================================
// Models/InventoryDto.cs — Data Transfer Objects for Inventory
// ============================================================
// These shapes carry inventory data between the API and callers.
// Note: InventoryDto includes LocationName (a friendly name),
// even though the entity only stores LocationID. The service
// layer joins the Location and adds the name before returning.
// ============================================================

namespace ManuPlan.Inventory.Models;

// Returned by GET endpoints.


public class InventoryDto
{
    public int InventoryID { get; set; }
    public int LocationID { get; set; }
    public string LocationName { get; set; } = string.Empty; // Human-readable name, resolved from the Location join
    public Guid ProductID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public decimal QuantityOnHand { get; set; }
    public decimal QuantityReserved { get; set; }
    public decimal ReorderPoint { get; set; }
    public DateTimeOffset LastUpdatedAt { get; set; } // Set automatically by the service, not by the caller
}

// Sent by caller in POST requests. No InventoryID (DB assigns it) and no LastUpdatedAt (service sets it).
public class CreateInventoryDto
{
    public int LocationID { get; set; }
    public Guid ProductID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public decimal QuantityOnHand { get; set; }
    public decimal QuantityReserved { get; set; }
    public decimal ReorderPoint { get; set; }
}

// Sent by caller in PUT requests. Allows changing location, quantities, and reorder point.
public class UpdateInventoryDto
{
    public int LocationID { get; set; }
    public Guid ProductID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public decimal QuantityOnHand { get; set; }
    public decimal QuantityReserved { get; set; }
    public decimal ReorderPoint { get; set; }
}


// WO Completion se aata hai — WorkExecution module call karta hai
public class WOCompletionDto
{
    public Guid WOID { get; set; }                    // Work order ID for traceability
    public Guid ProductID { get; set; }
    public decimal QuantityProduced { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public Guid PerformedByFK { get; set; }            // User who completed the WO

    // Product type from WorkExecution (Finished / Component) — determines target location
    // If null/empty, defaults to FG Warehouse for backward compatibility
    public string? ProductType { get; set; }
}

// ============================================================
// WO Consume — called by WorkExecution when WO moves to InProgress
// Deducts BOM components from source stores (Raw Material Store or Component Store)
// ============================================================
public class WOConsumeDto
{
    public Guid WOID { get; set; }
    public Guid ProductID { get; set; }                  // Product being manufactured (for traceability)
    public Guid PerformedByFK { get; set; }              // User who triggered the WO start
    public List<BOMConsumeLine> BOMLines { get; set; } = new();
}

public class BOMConsumeLine
{
    public Guid ComponentID { get; set; }                // Product being consumed
    public decimal Quantity { get; set; }                // Total qty to deduct (BOM qty × WO qty)
    public string ComponentType { get; set; } = "Raw";   // "Raw" or "Component" — determines source store
}

// ============================================================
// PO Receipt — called when supplier delivers material
// Adds raw material to Raw Material Store
// ============================================================
public class POReceiptDto
{
    public Guid ProductID { get; set; }
    public decimal Quantity { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public Guid PerformedByFK { get; set; }
    public string? SupplierName { get; set; }            // Optional supplier reference
    public Guid? ReferenceID { get; set; }               // Optional PO reference
}

// ============================================================
// Lot Hold — called by Quality when inspection fails
// Marks a specific lot as held (cannot be consumed)
// ============================================================
public class LotHoldDto
{
    public Guid ProductID { get; set; }
    public string LotBatch { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public Guid PerformedByFK { get; set; }              // Inspector who placed the hold
    public Guid? ReferenceID { get; set; }               // Link to NonConformance or InspectionResult
    public string? Notes { get; set; }                   // Optional reason note
}
