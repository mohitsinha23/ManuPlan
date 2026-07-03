using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManuPlan.CSFR.Models
{
    public class ProductionCost
    {
        [Key]
        public Guid CostID { get; set; }

        [Required]
        public Guid WOID { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal MaterialCost { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal LaborCost { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal OverheadCost { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal ScrapCost { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal TotalCost { get; set; }

        // Sale price per unit — supplied by Finance for profit calculation.
        // Optional: if not set, profit endpoint returns null margin.
        [Column(TypeName = "decimal(18,4)")]
        public decimal? SalePrice { get; set; }

        // Number of units produced — required for per-unit calculations.
        // If 0, treated as 1 (single batch).
        [Column(TypeName = "decimal(18,4)")]
        public decimal UnitsProduced { get; set; } = 1;

        public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
    }
}
