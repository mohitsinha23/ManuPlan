namespace ManuPlan.MPSAndMRP.DTOs.External
{
    public class WorkOrderExternalRequest
    {
        public Guid ProductID { get; set; }
        public string BOMVersion { get; set; }
        public string RoutingVersion { get; set; }
        public decimal QtyPlanned { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public Guid CreatedBy { get; set; }
    }

    public class WorkOrderExternalResponse
    {
        public Guid WOID { get; set; }
        public string Status { get; set; }
        public decimal QtyPlanned { get; set; }
    }
}
