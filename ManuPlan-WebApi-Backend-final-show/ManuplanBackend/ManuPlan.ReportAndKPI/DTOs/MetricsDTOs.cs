using System.Text.Json.Serialization;

namespace ManuPlan.ReportAndKPI.DTOs
{
    // ─────────────────────────────────────────────────────────────
    // Response shapes returned by the producer-module metric endpoints.
    // Property names match the JSON the producers emit (camelCase via System.Text.Json default).
    // ─────────────────────────────────────────────────────────────

    public class WorkOrderMetricsDto
    {
        [JsonPropertyName("workOrderId")] public Guid WorkOrderId { get; set; }
        [JsonPropertyName("productID")] public Guid ProductId { get; set; }
        [JsonPropertyName("qtyPlanned")] public decimal QtyPlanned { get; set; }
        [JsonPropertyName("qtyCompleted")] public decimal QtyCompleted { get; set; }
        [JsonPropertyName("dueDate")] public DateTime DueDate { get; set; }
        [JsonPropertyName("closedAt")] public DateTime? ClosedAt { get; set; }
        [JsonPropertyName("isOnTime")] public bool IsOnTime { get; set; }
    }

    public class OperationMetricsDto
    {
        [JsonPropertyName("operationId")] public Guid OperationId { get; set; }
        [JsonPropertyName("workOrderId")] public Guid WorkOrderId { get; set; }
        [JsonPropertyName("sequence")] public int Sequence { get; set; }
        [JsonPropertyName("actualTime")] public decimal ActualTime { get; set; }
        [JsonPropertyName("outputQty")] public decimal OutputQty { get; set; }
        [JsonPropertyName("scrapQty")] public decimal ScrapQty { get; set; }
        [JsonPropertyName("startAt")] public DateTime? StartAt { get; set; }
        [JsonPropertyName("endAt")] public DateTime? EndAt { get; set; }
    }

    public class ProductionLogMetricsDto
    {
        [JsonPropertyName("logId")] public Guid LogId { get; set; }
        [JsonPropertyName("workOrderId")] public Guid WorkOrderId { get; set; }
        [JsonPropertyName("operationId")] public Guid OperationId { get; set; }
        [JsonPropertyName("eventType")] public string EventType { get; set; } = string.Empty;
        [JsonPropertyName("timestamp")] public DateTime Timestamp { get; set; }
        [JsonPropertyName("details")] public string? Details { get; set; }
    }

    public class InspectionMetricsDto
    {
        [JsonPropertyName("totalInspected")] public int TotalInspected { get; set; }
        [JsonPropertyName("passed")] public int Passed { get; set; }
        [JsonPropertyName("failed")] public int Failed { get; set; }
        [JsonPropertyName("passRate")] public decimal PassRate { get; set; }
        [JsonPropertyName("dateFrom")] public DateTime DateFrom { get; set; }
        [JsonPropertyName("dateTo")] public DateTime DateTo { get; set; }
    }

    public class NonConformanceMetricsDto
    {
        [JsonPropertyName("criticalCount")] public int CriticalCount { get; set; }
        [JsonPropertyName("majorCount")] public int MajorCount { get; set; }
        [JsonPropertyName("minorCount")] public int MinorCount { get; set; }
        [JsonPropertyName("totalCount")] public int TotalCount { get; set; }
        [JsonPropertyName("reworkCount")] public int ReworkCount { get; set; }
        [JsonPropertyName("scrapCount")] public int ScrapCount { get; set; }
        [JsonPropertyName("useAsIsCount")] public int UseAsIsCount { get; set; }
        [JsonPropertyName("returnToSupplierCount")] public int ReturnToSupplierCount { get; set; }
        [JsonPropertyName("dateFrom")] public DateTime DateFrom { get; set; }
        [JsonPropertyName("dateTo")] public DateTime DateTo { get; set; }
    }

    public class NonConformanceDetailDto
    {
        [JsonPropertyName("nonConformanceId")] public Guid NonConformanceId { get; set; }
        [JsonPropertyName("workOrderId")] public Guid WorkOrderId { get; set; }
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("severity")] public string Severity { get; set; } = string.Empty;
        [JsonPropertyName("disposition")] public string? Disposition { get; set; }
        [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
        [JsonPropertyName("detectedAt")] public DateTime DetectedAt { get; set; }
    }

    public class InventoryLevelDto
    {
        [JsonPropertyName("inventoryId")] public int InventoryId { get; set; }
        [JsonPropertyName("productID")] public Guid ProductId { get; set; }
        [JsonPropertyName("location")] public string Location { get; set; } = string.Empty;
        [JsonPropertyName("quantityOnHand")] public decimal QuantityOnHand { get; set; }
        [JsonPropertyName("quantityReserved")] public decimal QuantityReserved { get; set; }
        [JsonPropertyName("reorderPoint")] public decimal ReorderPoint { get; set; }
        [JsonPropertyName("isStockOut")] public bool IsStockOut { get; set; }
        [JsonPropertyName("isBelowReorderPoint")] public bool IsBelowReorderPoint { get; set; }
    }

    public class MaterialMovementMetricsDto
    {
        [JsonPropertyName("totalIssues")] public int TotalIssues { get; set; }
        [JsonPropertyName("totalReceives")] public int TotalReceives { get; set; }
        [JsonPropertyName("totalAdjustments")] public int TotalAdjustments { get; set; }
        [JsonPropertyName("totalTransfers")] public int TotalTransfers { get; set; }
        [JsonPropertyName("totalReturns")] public int TotalReturns { get; set; }
        [JsonPropertyName("totalMovements")] public int TotalMovements { get; set; }
        [JsonPropertyName("dateFrom")] public DateTime DateFrom { get; set; }
        [JsonPropertyName("dateTo")] public DateTime DateTo { get; set; }
    }

    public class CycleCountMetricsDto
    {
        [JsonPropertyName("cycleCountId")] public int CycleCountId { get; set; }
        [JsonPropertyName("productID")] public Guid ProductId { get; set; }
        [JsonPropertyName("countedQty")] public decimal CountedQty { get; set; }
        [JsonPropertyName("discrepancy")] public decimal Discrepancy { get; set; }
        [JsonPropertyName("countedAt")] public DateTime CountedAt { get; set; }
    }

    // Costing DTOs map to CSFR's existing CostingReportsController response shapes.
    public class ScrapRateMetricsDto
    {
        [JsonPropertyName("totalScrapCost")] public decimal TotalScrapCost { get; set; }
        [JsonPropertyName("totalProductionCost")] public decimal TotalProductionCost { get; set; }
        [JsonPropertyName("scrapRatePercent")] public decimal ScrapRatePercent { get; set; }
        [JsonPropertyName("from")] public DateTime? From { get; set; }
        [JsonPropertyName("to")] public DateTime? To { get; set; }
    }

    public class CostSummaryMetricsDto
    {
        [JsonPropertyName("from")] public DateTime? From { get; set; }
        [JsonPropertyName("to")] public DateTime? To { get; set; }
        [JsonPropertyName("recordCount")] public int RecordCount { get; set; }
        [JsonPropertyName("totalMaterialCost")] public decimal TotalMaterialCost { get; set; }
        [JsonPropertyName("totalLaborCost")] public decimal TotalLaborCost { get; set; }
        [JsonPropertyName("totalOverheadCost")] public decimal TotalOverheadCost { get; set; }
        [JsonPropertyName("totalScrapCost")] public decimal TotalScrapCost { get; set; }
        [JsonPropertyName("totalCost")] public decimal TotalCost { get; set; }
    }
}
