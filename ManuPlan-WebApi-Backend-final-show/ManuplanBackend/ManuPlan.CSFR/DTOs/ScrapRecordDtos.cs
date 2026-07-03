using System.ComponentModel.DataAnnotations;

namespace ManuPlan.CSFR.DTOs
{
    public class ScrapRecordCreateDto
    {
        [Required]
        public Guid WOID { get; set; }

        [Required]
        public Guid ProductID { get; set; }

        [Range(0.0001, double.MaxValue)]
        public decimal Qty { get; set; }

        [MaxLength(255)]
        public string? Reason { get; set; }

        [Required]
        public Guid RecordedByFK { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CostImpact { get; set; }
    }

    public class ScrapRecordUpdateDto
    {
        [Range(0.0001, double.MaxValue)]
        public decimal Qty { get; set; }

        [MaxLength(255)]
        public string? Reason { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CostImpact { get; set; }
    }

    public class ScrapSummaryDto
    {
        public Guid ProductID { get; set; }
        public decimal TotalQty { get; set; }
        public decimal TotalCostImpact { get; set; }
        public int RecordCount { get; set; }
    }

    public class ScrapReasonSummaryDto
    {
        public string Reason { get; set; } = string.Empty;
        public decimal TotalQty { get; set; }
        public decimal TotalCostImpact { get; set; }
        public int RecordCount { get; set; }
    }
    public class ScrapRecordResponseDto
    {
        public Guid ScrapID { get; set; }
        public Guid WOID { get; set; }
        public Guid ProductID { get; set; }
        public string ProductTitle { get; set; } = string.Empty;
        public decimal Qty { get; set; }
        public string? Reason { get; set; }
        public Guid RecordedByFK { get; set; }
        public string RecordedByName { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; }
        public decimal CostImpact { get; set; }
    }
}
