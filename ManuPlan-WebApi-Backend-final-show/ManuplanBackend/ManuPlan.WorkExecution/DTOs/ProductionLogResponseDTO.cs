namespace ManuPlan.WorkExecution.DTOs
{
    public class ProductionLogResponseDTO
    {
        public Guid LogID { get; set; }
        public Guid WOID { get; set; }
        public Guid OpID { get; set; }
        public DateTime Timestamp { get; set; }
        public string EventType { get; set; }
        public object Details { get; set; }
        public Guid PerformedByFK { get; set; }
    }
}
