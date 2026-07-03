namespace ManuPlan.WorkExecution.Enums
{
    public enum WorkOrderStatus
    {
        Draft,
        Released,
        InProgress,
        Completed,
        Closed,
        Cancelled
    }

    public enum OperationStatus
    {
        Pending,
        InProgress,
        Completed,
        OnHold
    }

    public enum EventType
    {
        Start,
        Stop,
        Output,
        Quality
    }
}
