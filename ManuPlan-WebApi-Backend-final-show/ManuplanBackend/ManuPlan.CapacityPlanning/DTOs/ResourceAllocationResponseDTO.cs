namespace ManuPlan.CapacityPlanning.DTOs
{
    public class ResourceAllocationResponseDTO
    {
        public Guid AllocID { get; set; }
        public Guid WorkCenterID { get; set; }
        public string WorkCenterName { get; set; }
        public Guid WOID { get; set; }
        public Guid OpID { get; set; }
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public decimal AllocatedHours { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
