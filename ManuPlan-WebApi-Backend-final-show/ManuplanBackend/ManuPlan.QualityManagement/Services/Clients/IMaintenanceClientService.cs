// Services/Clients/IMaintenanceClientService.cs

using ManuPlan.QualityManagement.Models.InterService;

namespace ManuPlan.QualityManagement.Services.Clients;

public interface IMaintenanceClientService
{
    Task<bool> CreateMaintenanceWOAsync(InterServiceMaintenanceWODto dto);
}
