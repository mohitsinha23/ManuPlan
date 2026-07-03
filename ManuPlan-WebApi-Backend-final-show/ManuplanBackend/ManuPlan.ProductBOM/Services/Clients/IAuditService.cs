namespace ManuPlan.ProductBOM.Services.Clients
{
    public interface IAuditService
    {
       
        void Log(int action, int resourceType, string resourceId, object details);
    }
}
