using System.ComponentModel.DataAnnotations;
using ManuPlan.CSFR.Enums;

namespace ManuPlan.CSFR.DTOs
{
    public class ProductionCostCreateDto
    {
        [Required]
        public Guid WOID { get; set; }

        [Range(0, double.MaxValue)]
        public decimal MaterialCost { get; set; }

        [Range(0, double.MaxValue)]
        public decimal LaborCost { get; set; }

        [Range(0, double.MaxValue)]
        public decimal OverheadCost { get; set; }

        [Range(0, double.MaxValue)]
        public decimal ScrapCost { get; set; }
    }

    public class ProductionCostUpdateDto
    {
        [Range(0, double.MaxValue)]
        public decimal MaterialCost { get; set; }

        [Range(0, double.MaxValue)]
        public decimal LaborCost { get; set; }

        [Range(0, double.MaxValue)]
        public decimal OverheadCost { get; set; }

        [Range(0, double.MaxValue)]
        public decimal ScrapCost { get; set; }
    }

    public class RecalculateProductionCostDto
    {
        [Range(0, double.MaxValue)]
        public decimal MaterialCost { get; set; }

        [Range(0, double.MaxValue)]
        public decimal LaborCost { get; set; }

        [Range(0, double.MaxValue)]
        public decimal OverheadCost { get; set; }
    }

    // ============================================================
    // Auto-calculate production cost using rates instead of amounts.
    // System pulls actual quantities from Inventory + WE and multiplies
    // by the provided rates. Eliminates manual amount calculation.
    // ============================================================
    public class AutoCalculateProductionCostDto
    {
        // Per-unit material cost (₹ per consumed unit from Inventory)
        [Range(0, double.MaxValue)]
        public decimal MaterialUnitCost { get; set; }

        // Per-unit labor cost (₹ per produced unit)
        [Range(0, double.MaxValue)]
        public decimal LaborCostPerUnit { get; set; }

        // Per-unit overhead cost (₹ per produced unit)
        [Range(0, double.MaxValue)]
        public decimal OverheadCostPerUnit { get; set; }
    }

    // Response showing what the system auto-calculated and the source data
    public class AutoCalculateResultDto
    {
        public Guid WOID { get; set; }
        public Guid CostID { get; set; }

        // Source data pulled from other modules
        public decimal QtyProduced { get; set; }              // from WorkExecution
        public decimal TotalMaterialConsumed { get; set; }    // from Inventory (WOIssue movements)

        // Computed costs
        public decimal MaterialCost { get; set; }             // = TotalConsumed × MaterialUnitCost
        public decimal LaborCost { get; set; }                // = QtyProduced × LaborCostPerUnit
        public decimal OverheadCost { get; set; }             // = QtyProduced × OverheadCostPerUnit
        public decimal ScrapCost { get; set; }                // from existing scrap records
        public decimal TotalCost { get; set; }

        public string Source { get; set; } = "AutoCalculate";
        public DateTime CalculatedAt { get; set; }
    }

    public class VarianceDto
    {
        public Guid WOID { get; set; }
        public decimal StandardCost { get; set; }
        public decimal ActualCost { get; set; }
        public decimal Variance { get; set; }
        public decimal VariancePercent { get; set; }
    }

    public class GLExportLineDto
    {
        public Guid WOID { get; set; }
        public string GLAccount { get; set; } = string.Empty;
        public CostType CostType { get; set; }
        public decimal Amount { get; set; }
        public DateTime PostedAt { get; set; }
    }

    public class ScrapRateDto
    {
        public decimal TotalScrapCost { get; set; }
        public decimal TotalProductionCost { get; set; }
        public decimal ScrapRatePercent { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
    }

    public class CostSummaryDto
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int RecordCount { get; set; }
        public decimal TotalMaterialCost { get; set; }
        public decimal TotalLaborCost { get; set; }
        public decimal TotalOverheadCost { get; set; }
        public decimal TotalScrapCost { get; set; }
        public decimal TotalCost { get; set; }
    }
    public class ProductionCostResponseDto
    {
        public Guid CostID { get; set; }
        public Guid WOID { get; set; }
        public string WorkOrderDetails { get; set; } = string.Empty;
        public decimal MaterialCost { get; set; }
        public decimal LaborCost { get; set; }
        public decimal OverheadCost { get; set; }
        public decimal ScrapCost { get; set; }
        public decimal TotalCost { get; set; }
        public decimal? SalePrice { get; set; }
        public decimal UnitsProduced { get; set; }
        public DateTime CalculatedAt { get; set; }
    }

    // ============================================================
    // Profit calculation for a Work Order
    // ============================================================
    public class ProfitDto
    {
        public Guid WOID { get; set; }
        public Guid CostID { get; set; }
        public decimal UnitsProduced { get; set; }

        // Total figures
        public decimal TotalCost { get; set; }
        public decimal? TotalRevenue { get; set; }       // null if SalePrice not set
        public decimal? TotalProfit { get; set; }

        // Per-unit figures
        public decimal CostPerUnit { get; set; }
        public decimal? SalePricePerUnit { get; set; }
        public decimal? ProfitPerUnit { get; set; }

        // Margin %
        public decimal? ProfitMarginPercent { get; set; }

        // Cost breakdown for transparency
        public decimal MaterialCost { get; set; }
        public decimal LaborCost { get; set; }
        public decimal OverheadCost { get; set; }
        public decimal ScrapCost { get; set; }

        public DateTime CalculatedAt { get; set; }
        public string? Notes { get; set; }
    }

    // For setting sale price + units after WO completion
    public class SetSalePriceDto
    {
        [Required]
        [Range(0, double.MaxValue)]
        public decimal SalePrice { get; set; }

        [Range(0, double.MaxValue)]
        public decimal UnitsProduced { get; set; } = 1;
    }
}
