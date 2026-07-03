namespace PlanningService.Enums
{
    public enum MPSStatus
    {
        Draft,
        Active,
        Closed
    }

    public enum MRPRunStatus
    {
        Pending,
        Running,
        Completed,
        Failed
    }

    public enum PlannedOrderStatus
    {
        Open,
        Released,
        Completed,
        Cancelled
    }

    public enum SuggestedOrderType
    {
        PO,  // Purchase Order
        WO   // Work Order
    }
}