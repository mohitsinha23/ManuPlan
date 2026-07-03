namespace ManuPlan.MPSAndMRP.DTOs
{
    public class MRPParameters
    {
        public Guid ProductID { get; set; }
        public decimal FinalProductQty { get; set; }
        public DateTime RequiredDate { get; set; }
    }
}
