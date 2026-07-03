// ============================================================
// Repositories/LocationRepository.cs — Location Data Access
// ============================================================
// Implements ILocationRepository using Entity Framework Core.
// Every method talks directly to the database through AppDbContext.
//
// Flow reminder:
//   Controller → Service → Repository (this file) → Database
// ============================================================

using Microsoft.EntityFrameworkCore;
using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public class LocationRepository : ILocationRepository
{
    // AppDbContext is the EF Core gateway to the database.
    // It's injected by the DI container (registered in Program.cs).
    private readonly AppDbContext _context;

    public LocationRepository(AppDbContext context)
    {
        _context = context;
    }

    // Fetch every row from the Locations table.
    public async Task<IEnumerable<Location>> GetAllAsync()
    {
        return await _context.Locations.ToListAsync();
    }

    // Fetch one row by primary key. Returns null if not found.
    public async Task<Location?> GetByIdAsync(int id)
    {
        return await _context.Locations.FirstOrDefaultAsync(l => l.LocationID == id);
    }

    // Add a new row to the DB and save.
    public async Task<Location> CreateAsync(Location location)
    {
        _context.Locations.Add(location);
        await _context.SaveChangesAsync(); // EF sends INSERT to SQL Server here
        return location; // At this point, location.LocationID is populated by the DB
    }

    // Tell EF the entity has changed and save.
    public async Task<Location> UpdateAsync(Location location)
    {
        _context.Locations.Update(location); // EF marks all fields as "modified"
        await _context.SaveChangesAsync();   // EF sends UPDATE to SQL Server here
        return location;
    }

    // Find the row, remove it, save.
    public async Task<bool> DeleteAsync(int id)
    {
        var location = await _context.Locations.FindAsync(id);
        if (location is null) return false; // Nothing to delete — signal "not found"
        _context.Locations.Remove(location);
        await _context.SaveChangesAsync();
        return true;
    }
}
