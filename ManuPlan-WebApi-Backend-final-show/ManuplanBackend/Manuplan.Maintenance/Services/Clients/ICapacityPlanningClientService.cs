// Services/Clients/ICapacityPlanningClientService.cs
// Cross-service client to update WorkCenter status in CapacityPlanning module.

namespace ManuPlan.Maintenance.Services.Clients;

public interface ICapacityPlanningClientService
{
    // Sets WorkCenter status to UnderMaintenance.
    // Called when a breakdown WO is reported.
    // CapacityPlanning will auto-hold all in-progress operations at that WC.
    Task<bool> SetWorkCenterUnderMaintenanceAsync(Guid workCenterId);

    // Sets WorkCenter status back to Active.
    // Called when maintenance WO is completed.
    // CapacityPlanning will allow operations to resume.
    Task<bool> SetWorkCenterActiveAsync(Guid workCenterId);
}
