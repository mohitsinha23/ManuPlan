namespace ManuPlan.ReportAndKPI.DTOs
{
    // ─────────────────────────────────────────────────────────────
    // Typed shapes returned by IReportAggregationService.
    // These get serialised straight into Report.MetricsJSON.
    // ─────────────────────────────────────────────────────────────

    public class GenerateReportRequestDto
    {
        public string Scope { get; set; } = "Production"; // "Production" | "Quality" | "Inventory" | "Finance"
        public Guid? ProductId { get; set; }
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
    }

    public class ProductionReportMetricsDto
    {
        public OeeResponseDto OEE { get; set; } = new();
        public YieldResponseDto Yield { get; set; } = new();
        public OnTimeDeliveryResponseDto OnTimeDelivery { get; set; } = new();
        public CapacityUtilizationResponseDto CapacityUtilization { get; set; } = new();
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public List<string> Warnings { get; set; } = new();
    }

    public class QualityReportMetricsDto
    {
        public InspectionMetricsDto Inspections { get; set; } = new();
        public NonConformanceMetricsDto NonConformances { get; set; } = new();
        public List<NonConformanceDetailDto> NonConformanceDetails { get; set; } = new();
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public List<string> Warnings { get; set; } = new();
    }

    public class InventoryReportMetricsDto
    {
        public int InventoryLevelCount { get; set; }
        public int StockOutCount { get; set; }
        public int BelowReorderPointCount { get; set; }
        public MaterialMovementMetricsDto Movements { get; set; } = new();
        public int CycleCountSampleCount { get; set; }
        public decimal AverageDiscrepancy { get; set; }
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public List<string> Warnings { get; set; } = new();
    }

    public class FinanceReportMetricsDto
    {
        public ScrapRateMetricsDto ScrapRate { get; set; } = new();
        public CostSummaryMetricsDto CostSummary { get; set; } = new();
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public List<string> Warnings { get; set; } = new();
    }
}
