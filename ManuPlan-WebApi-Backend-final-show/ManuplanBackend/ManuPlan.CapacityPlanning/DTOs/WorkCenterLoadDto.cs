namespace ManuPlan.CapacityPlanning.DTOs
{
    public class WorkCenterLoadDto
    {
        public Guid WorkCenterID { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public decimal CapacityUnits { get; set; }
        public decimal AllocatedHours { get; set; }
        public decimal LoadPercent { get; set; }
        public int ActiveAllocations { get; set; }
        public bool IsUnderMaintenance { get; set; }
    }
}
