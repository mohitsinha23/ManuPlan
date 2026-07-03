using ManuPlan.ProductBOM.Enums;

namespace ManuPlan.ProductBOM.Models
{
    public class BOM
    {
        public Guid BOMID { get; set; }
        public Guid ProductID { get; set; }

        // Navigation Property
        public Product Product { get; set; }

        public string Version { get; set; }
        public string LinesJSON { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public BOMStatus Status { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}