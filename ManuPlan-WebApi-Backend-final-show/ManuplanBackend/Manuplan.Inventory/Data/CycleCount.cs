// ============================================================
// Data/CycleCount.cs — CycleCount Entity
// ============================================================
// A CycleCount is a physical stock-count record. Warehouse staff
// physically count how many units of a product are at a location,
// then record that number here.
//
// The system compares CountedQty against what the system thinks
// is there — the difference is recorded as Discrepancy.
// A non-zero Discrepancy triggers a review (Disputed) or an
// inventory adjustment (Adjusted).
// ============================================================

using ManuPlan.Inventory.Enums;

namespace ManuPlan.Inventory.Data;

public class CycleCount
{
    public int CountID { get; set; }             // Auto-generated primary key
    public int LocationID { get; set; }          // Where the physical count was done
    public Guid ProductID { get; set; }          // Which product was counted
    public string? LotBatch { get; set; }        // Optional: count can be for a specific lot/batch

    public decimal CountedQty { get; set; }      // What the staff physically counted
    public DateTimeOffset CountedAt { get; set; } // When the count was done

    public Guid PerformedByFK { get; set; }      // User ID of the person who counted

    // Discrepancy = CountedQty minus what the system had on record.
    // Positive means more stock found than expected; negative means less.
    public decimal Discrepancy { get; set; }

    public CycleCountStatus Status { get; set; } // Pending → Confirmed / Adjusted / Disputed

    // --- Resolution metadata (populated when a Supervisor resolves a discrepancy) ---
    public Guid? ResolvedByFK { get; set; }       // Supervisor user ID who closed the count
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? ResolutionReason { get; set; } // Required justification, max 500 chars (enforced in service)
    public bool IsResolved { get; set; }          // Convenience flag — true when Status != Pending

    // Navigation property — gives access to the full Location object after an .Include() call.
    public Location Location { get; set; } = null!;
}
