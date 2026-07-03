namespace ManuPlan.MPSAndMRP.DTOs
{
    public class PlannedOrderResponseDTO
    {
        public Guid PlanID { get; set; }
        public Guid ProductID { get; set; }
        public decimal Qty { get; set; }
        public DateTime RequiredDate { get; set; }
        public string SuggestedType { get; set; }
        public int Priority { get; set; }
        public string Status { get; set; }
        public Guid? RunID { get; set; }
    }
}
