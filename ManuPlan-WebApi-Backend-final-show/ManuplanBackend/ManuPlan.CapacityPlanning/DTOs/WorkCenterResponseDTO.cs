namespace ManuPlan.CapacityPlanning.DTOs
{
    public class WorkCenterResponseDTO
    {
        public Guid WorkCenterID { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public decimal CapacityUnits { get; set; }
        public object ShiftPattern { get; set; }
        public string Location { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
