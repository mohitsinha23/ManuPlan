using ManuPlan.ProductBOM.Enums;

namespace ManuPlan.ProductBOM.DTOs
{
    public class BOMResponseDto
    {
        public Guid BOMID { get; set; }
        public Guid ProductID { get; set; }
        public string ProductTitle { get; set; }
        public string ProductSKU { get; set; }
        public string Version { get; set; }
        public List<BOMLineEnrichedDto> Lines { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public BOMStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}