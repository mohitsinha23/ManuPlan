// ============================================================
// Services/LocationService.cs — Location Business Logic
// ============================================================
// The three things this service does on every operation:
//   1. Convert incoming DTO → entity (for writing)
//   2. Delegate database work to the repository
//   3. Convert entity → DTO (for returning to the controller)
//
// The private MapToDto method does step 3 and is reused everywhere
// so the conversion logic is only written once.
// ============================================================

using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services.Clients;

namespace ManuPlan.Inventory.Services;

public class LocationService : ILocationService
{
    // The repository is injected — this service never touches AppDbContext directly.
    private readonly ILocationRepository _repository;
    private readonly IAuditService _audit;

    public LocationService(ILocationRepository repository, IAuditService audit)
    {
        _repository = repository;
        _audit      = audit;
    }

    public async Task<IEnumerable<LocationDto>> GetAllAsync()
    {
        var locations = await _repository.GetAllAsync();
        // .Select(MapToDto) converts every Location entity to a LocationDto.
        return locations.Select(MapToDto);
    }

    public async Task<LocationDto?> GetByIdAsync(int id)
    {
        var location = await _repository.GetByIdAsync(id);
        // Null-propagation: if the repository returns null, we return null to the controller.
        return location is null ? null : MapToDto(location);
    }

    public async Task<LocationDto> CreateAsync(CreateLocationDto dto)
    {
        // Build a new entity from the DTO — LocationID is 0, DB will assign it.
        var location = new Location
        {
            Name = dto.Name,
            Type = dto.Type,
            AddressJSON = dto.AddressJSON,
            Status = dto.Status
        };
        var created = await _repository.CreateAsync(location);
        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.Location,
            created.LocationID.ToString(),
            new { created.Name, created.Type, created.Status });
        return MapToDto(created); // created.LocationID is now the real DB-assigned ID
    }

    public async Task<LocationDto?> UpdateAsync(int id, UpdateLocationDto dto)
    {
        // First, fetch the existing row — we need it to call Update correctly in EF Core.
        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return null; // Signal "not found" to the controller

        // Apply the changes from the DTO onto the existing entity.
        existing.Name = dto.Name;
        existing.Type = dto.Type;
        existing.AddressJSON = dto.AddressJSON;
        existing.Status = dto.Status;

        var updated = await _repository.UpdateAsync(existing);
        _audit.Log(
            AuditService.Actions.Updated,
            AuditService.Resources.Location,
            id.ToString(),
            new { dto.Name, dto.Type, dto.Status });
        return MapToDto(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        _audit.Log(
            AuditService.Actions.Deleted,
            AuditService.Resources.Location,
            id.ToString(),
            new { id });
        return await _repository.DeleteAsync(id);
    }

    // Maps a Location entity to a LocationDto.
    // Static because it needs no instance state — just a pure conversion.
    private static LocationDto MapToDto(Location location) => new()
    {
        LocationID = location.LocationID,
        Name = location.Name,
        Type = location.Type,
        AddressJSON = location.AddressJSON,
        Status = location.Status
    };
}
