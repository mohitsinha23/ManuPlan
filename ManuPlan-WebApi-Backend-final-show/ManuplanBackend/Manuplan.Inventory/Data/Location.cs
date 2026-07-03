// ============================================================
// Data/Location.cs — Location Entity (maps to "Locations" table)
// ============================================================
// A Location is a physical place in the factory/warehouse where
// materials are stored or used — e.g. "Warehouse A", "Work Center 3".
//
// This class is an EF Core entity, meaning each instance of this
// class represents one row in the Locations database table.
// ============================================================

using ManuPlan.Inventory.Enums;

namespace ManuPlan.Inventory.Data;

public class Location
{
    public int LocationID { get; set; }          // Auto-generated primary key
    public string Name { get; set; } = string.Empty; // Human-readable name, e.g. "Warehouse A"
    public LocationType Type { get; set; }       // Warehouse / Store / WorkCenter (see Enums)
    public string? AddressJSON { get; set; }     // Optional address stored as a JSON string
    public LocationStatus Status { get; set; }   // Active = in use, Inactive = decommissioned

    // --- Navigation Properties (EF Core "joins") ---
    // These are NOT columns in the DB. EF Core fills them when you call .Include().
    // They let you navigate from a Location to everything related to it.

    public ICollection<InventoryRecord> Inventories { get; set; } = new List<InventoryRecord>();
    // All movements where this location was the SOURCE (material left from here).
    public ICollection<MaterialMovement> FromMovements { get; set; } = new List<MaterialMovement>();
    // All movements where this location was the DESTINATION (material arrived here).
    public ICollection<MaterialMovement> ToMovements { get; set; } = new List<MaterialMovement>();
    public ICollection<CycleCount> CycleCounts { get; set; } = new List<CycleCount>();
}
