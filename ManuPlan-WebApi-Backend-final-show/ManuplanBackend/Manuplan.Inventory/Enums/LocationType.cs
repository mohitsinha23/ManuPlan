// ============================================================
// Enums/LocationType.cs
// ============================================================
// Describes what kind of physical place a Location is.
// Stored as a text string in the database (e.g. "Warehouse").
// ============================================================

namespace ManuPlan.Inventory.Enums;

public enum LocationType
{
    Warehouse,   // Large storage area for bulk materials
    Store,       // Smaller local storage (e.g. line-side store)
    WorkCenter   // Production area where materials are consumed
}
