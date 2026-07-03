// Services/Clients/IInventoryClientService.cs

using ManuPlan.Maintenance.Models.InterService;

namespace ManuPlan.Maintenance.Services.Clients;

public interface IInventoryClientService
{
    Task<bool> CreateMaterialMovementAsync(InterServiceMaterialMovementDto dto);
}
