// ============================================================
// Data/Inventory.cs — InventoryRecord Entity (maps to "Inventories" table)
// ============================================================
// An InventoryRecord tracks how much of a specific product (identified
// by a Lot/Batch number) is sitting at a specific Location right now.
//
// Example row: Product X, Lot "LOT-001", at Warehouse A = 500 units on hand.
// ============================================================

using System.ComponentModel.DataAnnotations.Schema;

namespace ManuPlan.Inventory.Data;

// The class is called InventoryRecord in C# but maps to a table named "Inventories" in SQL.
[Table("Inventories")]
public class InventoryRecord
{
    public int InventoryID { get; set; }         // Auto-generated primary key
    public int LocationID { get; set; }          // Foreign key → which location holds this stock
    public Guid ProductID { get; set; }          // Which product this stock belongs to
    public string LotBatch { get; set; } = string.Empty; // Lot/Batch number for traceability (e.g. "LOT-2024-001")
    public string? SerialNumber { get; set; }    // Optional: for serialised items (individual units)

    public decimal QuantityOnHand { get; set; }     // Total quantity physically present
    public decimal QuantityReserved { get; set; }   // Quantity already allocated to work orders (not available for use)
    // When QuantityOnHand drops to or below this number, the reorder-alerts endpoint flags it.
    public decimal ReorderPoint { get; set; }

    public DateTimeOffset LastUpdatedAt { get; set; } // Timestamp of the last change (auto-set by the service)

    // Navigation property — gives access to the full Location object after an .Include() call.
    public Location Location { get; set; } = null!;
}
