// ============================================================
// Services/ILocationService.cs — Service Contract
// ============================================================
// The service layer sits BETWEEN controllers and repositories.
// It works entirely with DTOs (not raw entities) — the controller
// only ever sees DTOs, never database entity classes.
//
// Responsibilities of the service:
//   • Map incoming DTOs → entity objects (for saving)
//   • Call the repository to read/write the database
//   • Map entity objects → DTOs (for returning to the controller)
//   • Apply any business rules (e.g. set timestamps, validate logic)
// ============================================================

using ManuPlan.Inventory.Models;

namespace ManuPlan.Inventory.Services;

public interface ILocationService
{
    Task<IEnumerable<LocationDto>> GetAllAsync();
    Task<LocationDto?> GetByIdAsync(int id);
    Task<LocationDto> CreateAsync(CreateLocationDto dto);
    // Returns null if the location with the given id doesn't exist.
    Task<LocationDto?> UpdateAsync(int id, UpdateLocationDto dto);
    // Returns false if the location wasn't found.
    Task<bool> DeleteAsync(int id);
}
