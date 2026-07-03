namespace ManuPlan.CapacityPlanning.Enums
{
    public enum WorkCenterType
    {
        Machine,
        Assembly,
        Paint,
        Quality,
        Warehouse
    }

    public enum WorkCenterStatus
    {
        Active,
        Inactive,
        UnderMaintenance
    }

    public enum AllocationStatus
    {
        Planned,
        Confirmed,
        InProgress,
        Completed,
        Cancelled
    }
}
