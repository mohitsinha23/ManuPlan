// Services/Clients/IQualityClientService.cs

using ManuPlan.Inventory.Models.InterService;

namespace ManuPlan.Inventory.Services.Clients;

public interface IQualityClientService
{
    Task<bool> CreateNonConformanceAsync(InterServiceNonConformanceDto dto);
}
