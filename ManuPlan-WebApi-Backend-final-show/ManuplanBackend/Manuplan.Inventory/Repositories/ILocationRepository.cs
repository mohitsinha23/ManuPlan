// ============================================================
// Repositories/ILocationRepository.cs — Repository Contract
// ============================================================
// This interface defines WHAT the repository can do with Locations.
// It does NOT say HOW (that's in LocationRepository.cs).
//
// Using an interface lets you swap the real database for a fake
// in-memory one during unit testing, without changing any other code.
// ============================================================

using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public interface ILocationRepository
{
    Task<IEnumerable<Location>> GetAllAsync();           // Fetch every location
    Task<Location?> GetByIdAsync(int id);                // Fetch one by ID; null if not found
    Task<Location> CreateAsync(Location location);       // Insert a new row, return the saved entity
    Task<Location> UpdateAsync(Location location);       // Save changes to an existing row
    Task<bool> DeleteAsync(int id);                      // Delete by ID; returns false if not found
}
