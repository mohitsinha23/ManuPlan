// ============================================================
// Models/CycleCountDto.cs — DTOs for Cycle Counts
// ============================================================
// Three shapes are needed:
//   CycleCountDto        → what the API returns (GET)
//   CreateCycleCountDto  → what caller sends to record a new count (POST)
//   UpdateCycleCountDto  → what caller sends to update count result/status (PATCH)
// ============================================================

using ManuPlan.Inventory.Enums;

namespace ManuPlan.Inventory.Models;

// Returned by GET endpoints.
public class CycleCountDto
{
    public int CountID { get; set; }
    public int LocationID { get; set; }
    public string LocationName { get; set; } = string.Empty; // Resolved from the Location join
    public Guid ProductID { get; set; }
    public string? LotBatch { get; set; }    // Null if this was a product-level count (not lot-specific)
    public decimal CountedQty { get; set; }
    public decimal SystemQty { get; set; }   // Sum of QuantityOnHand from Inventories matching ProductID + LocationID (+ LotBatch)
    public DateTimeOffset CountedAt { get; set; }
    public Guid PerformedByFK { get; set; }
    public decimal Discrepancy { get; set; } // CountedQty - SystemQty (positive = more found, negative = less found)
    public CycleCountStatus Status { get; set; }

    // --- Resolution metadata (null when Status == Pending) ---
    public Guid? ResolvedByFK { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? ResolutionReason { get; set; }
    public bool IsResolved { get; set; }
}

// Sent by a Supervisor to close out a discrepancy.
// Action picks the terminal status; Reason is mandatory free text.
public class ResolveCycleCountDto
{
    public CycleCountStatus Action { get; set; }   // Confirmed | Adjusted | Disputed
    public string Reason { get; set; } = string.Empty;
}

// Sent by caller to record a brand-new physical count.
// CountedAt is optional — defaults to UtcNow if not provided.
public class CreateCycleCountDto
{
    public int LocationID { get; set; }
    public Guid ProductID { get; set; }
    public string? LotBatch { get; set; }
    public decimal CountedQty { get; set; }
    public DateTimeOffset? CountedAt { get; set; } // Optional; defaults to now
    public Guid PerformedByFK { get; set; }
    public decimal Discrepancy { get; set; }
    public CycleCountStatus Status { get; set; }
}

// Sent by caller to update an existing count (e.g. supervisor confirms/disputes it).
// LocationID and ProductID are not here because they don't change after creation.
public class UpdateCycleCountDto
{
    public decimal CountedQty { get; set; }
    public DateTimeOffset CountedAt { get; set; }
    public Guid PerformedByFK { get; set; }
    public decimal Discrepancy { get; set; }
    public CycleCountStatus Status { get; set; } // Use this to move: Pending → Confirmed/Adjusted/Disputed
}
