// ============================================================
// Enums/LocationStatus.cs
// ============================================================
// Whether a Location is currently usable.
// Inactive locations are kept for historical data but cannot
// receive new inventory transactions.
// ============================================================

namespace ManuPlan.Inventory.Enums;

public enum LocationStatus
{
    Active,   // Location is open and accepting materials
    Inactive  // Location is closed / decommissioned
}
