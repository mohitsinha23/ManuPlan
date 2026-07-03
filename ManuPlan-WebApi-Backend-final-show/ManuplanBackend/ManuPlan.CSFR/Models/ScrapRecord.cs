using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManuPlan.CSFR.Models
{
    public class ScrapRecord
    {
        [Key]
        public Guid ScrapID { get; set; }

        [Required]
        public Guid WOID { get; set; }

        [Required]
        public Guid ProductID { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal Qty { get; set; }

        [MaxLength(255)]
        public string? Reason { get; set; }

        public Guid RecordedByFK { get; set; }

        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

        [Column(TypeName = "decimal(18,4)")]
        public decimal CostImpact { get; set; }
    }
}
