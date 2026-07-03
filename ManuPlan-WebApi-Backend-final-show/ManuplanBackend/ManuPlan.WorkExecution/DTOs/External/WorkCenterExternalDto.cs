namespace ManuPlan.WorkExecution.DTOs.External
{
    public class WorkCenterExternalDto
    {
        public Guid WorkCenterID { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public decimal CapacityUnits { get; set; }
    }
}
