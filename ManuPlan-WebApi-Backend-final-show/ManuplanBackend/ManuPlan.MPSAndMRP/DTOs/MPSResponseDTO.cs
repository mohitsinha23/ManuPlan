namespace ManuPlan.MPSAndMRP.DTOs
{
    public class MPSResponseDTO
    {
        public Guid MPSID { get; set; }
        public Guid ProductID { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public string DemandPlanJSON { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; }
    }
}
