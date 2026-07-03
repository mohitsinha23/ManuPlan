// ============================================================
// Enums/CycleCountStatus.cs
// ============================================================
// The workflow state of a physical inventory count.
// A count starts as Pending and moves through approval steps.
// ============================================================

namespace ManuPlan.Inventory.Enums;

public enum CycleCountStatus
{
    Pending,    // Count has been recorded but not yet reviewed
    Confirmed,  // Supervisor has reviewed and accepted — no discrepancy or discrepancy accepted as-is
    Adjusted,   // The inventory record was updated to match the counted quantity
    Disputed    // Count result is being questioned and needs re-counting or investigation
}
