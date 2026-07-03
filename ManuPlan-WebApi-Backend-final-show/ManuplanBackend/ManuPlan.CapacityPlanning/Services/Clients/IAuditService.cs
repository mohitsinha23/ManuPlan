namespace ManuPlan.CapacityPlanning.Services.Clients
{
    public interface IAuditService
    {
        /// <summary>
        /// Fire-and-forget audit log. Never blocks the caller.
        /// Use AuditService.Actions and AuditService.Resources constants.
        /// </summary>
        void Log(int action, int resourceType, string resourceId, object details);
    }
}
