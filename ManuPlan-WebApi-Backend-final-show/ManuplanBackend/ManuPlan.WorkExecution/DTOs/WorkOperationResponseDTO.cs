namespace ManuPlan.WorkExecution.DTOs
{
    public class WorkOperationResponseDTO
    {
        public Guid OpID { get; set; }
        public Guid WOID { get; set; }
        public int OpSeq { get; set; }
        public Guid WorkCenterID { get; set; }
        public Guid? AssignedToFK { get; set; }
        public DateTime? StartAt { get; set; }
        public DateTime? EndAt { get; set; }
        public decimal ActualTime { get; set; }
        public decimal OutputQty { get; set; }
        public decimal ScrapQty { get; set; }
        public string Status { get; set; }

    }
}
