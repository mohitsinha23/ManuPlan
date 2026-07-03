
namespace ManuPlan.WorkExecution.DTOs.External
{
    public class ResourceAllocationExternalRequest
    {
        public Guid WorkCenterID { get; set; }
        public Guid WOID { get; set; }
        public Guid OpID { get; set; }
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public decimal AllocatedHours { get; set; }
    }

    public class ResourceAllocationExternalResponse
    {
        public Guid AllocID { get; set; }
        public string Status { get; set; }
        public decimal AllocatedHours { get; set; }
    }
}
