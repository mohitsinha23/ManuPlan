using System.Text.Json.Serialization;

namespace ManuPlan.WorkExecution.DTOs
{
    public class WorkOrderResponseDTO
    {
        public Guid WOID { get; set; }
        public Guid ProductID { get; set; }
        public string BOMVersion { get; set; }
        public string RoutingVersion { get; set; }
        public decimal QtyPlanned { get; set; }
        public decimal QtyCompleted { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReleasedAt { get; set; }
        public DateTime? InProgressAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<WorkOperationResponseDTO> Operations { get; set; }
    }
}
