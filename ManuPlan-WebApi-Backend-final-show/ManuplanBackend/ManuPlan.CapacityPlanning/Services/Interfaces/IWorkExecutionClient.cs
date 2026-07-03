namespace ManuPlan.CapacityPlanning.Services.Interfaces
{
    public interface IWorkExecutionClient
    {
        Task<bool> WorkOrderExistsAsync(Guid woid);
        Task<bool> WorkOperationExistsAsync(Guid opId);

        Task<bool> HoldOperationsByWorkCenterAsync(Guid workcenterId);
    }
}
