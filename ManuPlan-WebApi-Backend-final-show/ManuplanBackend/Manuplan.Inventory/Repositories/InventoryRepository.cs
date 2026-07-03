// ============================================================
// Repositories/InventoryRepository.cs — Inventory Data Access
// ============================================================
// Key pattern here: every query uses .Include(i => i.Location).
// This is EF Core's way of doing a JOIN — it loads the related
// Location row alongside the InventoryRecord so the service
// can read location.Name without a second database call.
// ============================================================

using Microsoft.EntityFrameworkCore;
using ManuPlan.Inventory.Data;

namespace ManuPlan.Inventory.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly AppDbContext _context;

    public InventoryRepository(AppDbContext context)
    {
        _context = context;
    }

    // .Include(i => i.Location) = SQL JOIN on Locations table so Location.Name is available.
    public async Task<IEnumerable<InventoryRecord>> GetAllAsync()
    {
        return await _context.Inventories
            .Include(i => i.Location)
            .ToListAsync();
    }

    public async Task<InventoryRecord?> GetByIdAsync(int id)
    {
        return await _context.Inventories
            .Include(i => i.Location)
            .FirstOrDefaultAsync(i => i.InventoryID == id);
    }

    // WHERE LocationID = locationId — shows everything stored at one physical location.
    public async Task<IEnumerable<InventoryRecord>> GetByLocationAsync(int locationId)
    {
        return await _context.Inventories
            .Include(i => i.Location)
            .Where(i => i.LocationID == locationId)
            .ToListAsync();
    }

    // WHERE ProductID = productId — shows all lots of one product across all locations.
    public async Task<IEnumerable<InventoryRecord>> GetByProductAsync(Guid productId)
    {
        return await _context.Inventories
            .Include(i => i.Location)
            .Where(i => i.ProductID == productId)
            .ToListAsync();
    }

    // Low-stock alert: WHERE QuantityOnHand <= ReorderPoint.
    // EF Core translates this LINQ into SQL automatically.
    public async Task<IEnumerable<InventoryRecord>> GetReorderAlertsAsync()
    {
        return await _context.Inventories
            .Include(i => i.Location)
            .Where(i => i.QuantityOnHand <= i.ReorderPoint)
            .ToListAsync();
    }

    // After INSERT we call GetByIdAsync so the returned object has the Location included.
    public async Task<InventoryRecord> CreateAsync(InventoryRecord inventory)
    {
        _context.Inventories.Add(inventory);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(inventory.InventoryID) ?? inventory;
    }

    // Same pattern after UPDATE — reload the full row with Location joined.
    public async Task<InventoryRecord> UpdateAsync(InventoryRecord inventory)
    {
        _context.Inventories.Update(inventory);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(inventory.InventoryID) ?? inventory;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var inventory = await _context.Inventories.FindAsync(id);
        if (inventory is null) return false;
        _context.Inventories.Remove(inventory);
        await _context.SaveChangesAsync();
        return true;
    }
}
