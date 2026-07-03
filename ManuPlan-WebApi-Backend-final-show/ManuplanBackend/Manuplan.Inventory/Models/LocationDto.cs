// ============================================================
// Models/LocationDto.cs — Data Transfer Objects for Location
// ============================================================
// DTOs (Data Transfer Objects) are the shapes of data that the
// API sends and receives. They are NOT the database entities —
// they are "safe" versions that only expose what the caller needs.
//
// Why separate DTOs from entities?
//   • You don't expose internal DB IDs or navigation collections
//     to the outside world unless you choose to.
//   • Create/Update DTOs only include fields the caller can set
//     (e.g. LocationID is not in CreateLocationDto because the DB
//     generates it automatically).
// ============================================================

using ManuPlan.Inventory.Enums;

namespace ManuPlan.Inventory.Models;

// Returned by GET endpoints — includes the ID so callers can reference this location.
public class LocationDto
{
    public int LocationID { get; set; }
    public string Name { get; set; } = string.Empty;
    public LocationType Type { get; set; }
    public string? AddressJSON { get; set; }
    public LocationStatus Status { get; set; }
}

// Sent by the caller in POST (create) requests — no ID, the DB assigns it.
public class CreateLocationDto
{
    public string Name { get; set; } = string.Empty;
    public LocationType Type { get; set; }
    public string? AddressJSON { get; set; }
    public LocationStatus Status { get; set; }
}

// Sent by the caller in PUT (update) requests — ID comes from the URL, not the body.
public class UpdateLocationDto
{
    public string Name { get; set; } = string.Empty;
    public LocationType Type { get; set; }
    public string? AddressJSON { get; set; }
    public LocationStatus Status { get; set; }
}
