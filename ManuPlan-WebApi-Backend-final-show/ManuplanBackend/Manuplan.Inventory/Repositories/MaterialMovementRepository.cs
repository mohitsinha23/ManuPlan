// ============================================================
// Repositories/MaterialMovementRepository.cs — Movement Data Access
// ============================================================
// Every query joins BOTH FromLocation and ToLocation because callers
// always want to see the human-readable location names in responses.
//
// ReverseAsync is the only "update" operation — it flips Status to
// Reversed. It refuses to act if the movement is already reversed,
// returning null so the service can return 404 to the caller.
// ============================================================

using Microsoft.EntityFrameworkCore;
using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Enums;

namespace ManuPlan.Inventory.Repositories;

public class MaterialMovementRepository : IMaterialMovementRepository
{
    private readonly AppDbContext _context;

    public MaterialMovementRepository(AppDbContext context)
    {
        _context = context;
    }

    // Two .Include() calls = two JOINs so both location names are available.
    public async Task<IEnumerable<MaterialMovement>> GetAllAsync()
    {
        return await _context.MaterialMovements
            .Include(m => m.FromLocation)
            .Include(m => m.ToLocation)
            .ToListAsync();
    }

    public async Task<MaterialMovement?> GetByIdAsync(int id)
    {
        return await _context.MaterialMovements
            .Include(m => m.FromLocation)
            .Include(m => m.ToLocation)
            .FirstOrDefaultAsync(m => m.MoveID == id);
    }

    // Lot traceability query: all movements (ever) for a given lot/batch string.
    public async Task<IEnumerable<MaterialMovement>> GetByLotBatchAsync(string lotBatch)
    {
        return await _context.MaterialMovements
            .Include(m => m.FromLocation)
            .Include(m => m.ToLocation)
            .Where(m => m.LotBatch == lotBatch)
            .ToListAsync();
    }

    // After INSERT, reload the full row (with locations) so the response includes location names.
    public async Task<MaterialMovement> CreateAsync(MaterialMovement movement)
    {
        _context.MaterialMovements.Add(movement);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(movement.MoveID) ?? movement;
    }

    // Void the movement. Guard: if already reversed, return null (caller treats it as 404).
    public async Task<MaterialMovement?> ReverseAsync(int id)
    {
        var movement = await _context.MaterialMovements.FindAsync(id);
        if (movement is null || movement.Status == MaterialMovementStatus.Reversed) return null;

        movement.Status = MaterialMovementStatus.Reversed; // Only this field changes
        await _context.SaveChangesAsync();
        return await GetByIdAsync(id); // Return with locations joined
    }

    public async Task<IEnumerable<MaterialMovement>> GetByDateRangeAsync(DateTime from, DateTime to)
    {
        var fromOffset = new DateTimeOffset(from, TimeSpan.Zero);
        var toOffset = new DateTimeOffset(to, TimeSpan.Zero);

        return await _context.MaterialMovements
            .AsNoTracking()
            .Where(m => m.PerformedAt >= fromOffset && m.PerformedAt <= toOffset)
            .ToListAsync();
    }

    public async Task<bool> ExistsForWOAsync(Guid woid)
    {
        return await _context.MaterialMovements
            .AnyAsync(m =>
                m.ReferenceID == woid &&
                m.Reason == MaterialMovementReason.WOIssue &&
                m.Status != MaterialMovementStatus.Reversed);
    }
}
