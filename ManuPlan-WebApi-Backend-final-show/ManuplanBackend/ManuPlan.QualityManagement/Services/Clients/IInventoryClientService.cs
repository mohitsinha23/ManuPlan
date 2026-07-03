// Services/Clients/IInventoryClientService.cs

using ManuPlan.QualityManagement.Models.InterService;

namespace ManuPlan.QualityManagement.Services.Clients;

public interface IInventoryClientService
{
    Task<bool> CreateMaterialMovementAsync(InterServiceMaterialMovementDto dto);

    // Calls the dedicated /api/v1/inventory/lot-hold endpoint.
    // Semantically clearer than CreateMaterialMovementAsync for quality holds.
    Task<bool> PlaceLotHoldAsync(InterServiceLotHoldDto dto);

    // Calls /api/v1/inventory/lot-release to lift a quality hold on a lot.
    Task<bool> ReleaseLotHoldAsync(InterServiceLotHoldDto dto);
}
