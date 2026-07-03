using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Services.Clients;

namespace ManuPlan.ReportAndKPI.Services
{
    public class ReportAggregationService : IReportAggregationService
    {
        private readonly IWorkExecutionClient _weClient;
        private readonly IQualityMetricsClient _qualClient;
        private readonly IInventoryMetricsClient _invClient;
        private readonly ICostingMetricsClient _costClient;
        private readonly ILogger<ReportAggregationService> _logger;

        public ReportAggregationService(
            IWorkExecutionClient weClient,
            IQualityMetricsClient qualClient,
            IInventoryMetricsClient invClient,
            ICostingMetricsClient costClient,
            ILogger<ReportAggregationService> logger)
        {
            _weClient = weClient;
            _qualClient = qualClient;
            _invClient = invClient;
            _costClient = costClient;
            _logger = logger;
        }

        public async Task<ProductionReportMetricsDto> GenerateProductionAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default)
        {
            var result = new ProductionReportMetricsDto { DateFrom = from, DateTo = to };

            // Fan out the three independent calls in parallel.
            var opsTask = SafeAsync(() => _weClient.GetOperationsAsync(productId, from, to, ct), result.Warnings, "operations");
            var wosTask = SafeAsync(() => _weClient.GetWorkOrdersAsync(productId, from, to, ct), result.Warnings, "workorders");
            var inspectTask = SafeAsync(() => _qualClient.GetInspectionMetricsAsync(productId, from, to, ct), result.Warnings, "quality-inspections");

            await Task.WhenAll(opsTask, wosTask, inspectTask);

            var operations = opsTask.Result ?? new List<OperationMetricsDto>();
            var workOrders = wosTask.Result ?? new List<WorkOrderMetricsDto>();
            var inspections = inspectTask.Result ?? new InspectionMetricsDto();

            result.OEE = CalculateOee(operations, inspections);
            result.Yield = CalculateYield(operations);
            result.OnTimeDelivery = CalculateOnTimeDelivery(workOrders);
            result.CapacityUtilization = CalculateCapacityUtilization(operations);

            return result;
        }

        public async Task<QualityReportMetricsDto> GenerateQualityAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default)
        {
            var result = new QualityReportMetricsDto { DateFrom = from, DateTo = to };

            var inspectionsTask = SafeAsync(() => _qualClient.GetInspectionMetricsAsync(productId, from, to, ct), result.Warnings, "quality-inspections");
            var ncTask = SafeAsync(() => _qualClient.GetNonConformanceMetricsAsync(from, to, ct), result.Warnings, "quality-non-conformances");
            var ncDetailsTask = SafeAsync(() => _qualClient.GetNonConformanceDetailsAsync(productId, from, to, ct), result.Warnings, "quality-nc-details");

            await Task.WhenAll(inspectionsTask, ncTask, ncDetailsTask);

            result.Inspections = inspectionsTask.Result ?? new InspectionMetricsDto();
            result.NonConformances = ncTask.Result ?? new NonConformanceMetricsDto();
            result.NonConformanceDetails = ncDetailsTask.Result ?? new List<NonConformanceDetailDto>();

            return result;
        }

        public async Task<InventoryReportMetricsDto> GenerateInventoryAsync(DateTime from, DateTime to, CancellationToken ct = default)
        {
            var result = new InventoryReportMetricsDto { DateFrom = from, DateTo = to };

            var levelsTask = SafeAsync(() => _invClient.GetInventoryLevelsAsync(to, ct), result.Warnings, "inventory-levels");
            var movementsTask = SafeAsync(() => _invClient.GetMovementMetricsAsync(from, to, ct), result.Warnings, "inventory-movements");
            var cycleTask = SafeAsync(() => _invClient.GetCycleCountsAsync(from, to, ct), result.Warnings, "inventory-cycle-counts");

            await Task.WhenAll(levelsTask, movementsTask, cycleTask);

            var levels = levelsTask.Result ?? new List<InventoryLevelDto>();
            var cycle = cycleTask.Result ?? new List<CycleCountMetricsDto>();

            result.InventoryLevelCount = levels.Count;
            result.StockOutCount = levels.Count(l => l.IsStockOut);
            result.BelowReorderPointCount = levels.Count(l => l.IsBelowReorderPoint);
            result.Movements = movementsTask.Result ?? new MaterialMovementMetricsDto();
            result.CycleCountSampleCount = cycle.Count;
            result.AverageDiscrepancy = cycle.Count > 0
                ? Math.Round(cycle.Average(c => c.Discrepancy), 2)
                : 0m;

            return result;
        }

        public async Task<FinanceReportMetricsDto> GenerateFinanceAsync(DateTime from, DateTime to, CancellationToken ct = default)
        {
            var result = new FinanceReportMetricsDto { DateFrom = from, DateTo = to };

            var scrapTask = SafeAsync(() => _costClient.GetScrapRateAsync(from, to, ct), result.Warnings, "costing-scrap-rate");
            var summaryTask = SafeAsync(() => _costClient.GetCostSummaryAsync(from, to, ct), result.Warnings, "costing-cost-summary");

            await Task.WhenAll(scrapTask, summaryTask);

            result.ScrapRate = scrapTask.Result ?? new ScrapRateMetricsDto();
            result.CostSummary = summaryTask.Result ?? new CostSummaryMetricsDto();

            return result;
        }

        // ─── Calculation helpers ─────────────────────────────────────────

        private static OeeResponseDto CalculateOee(List<OperationMetricsDto> operations, InspectionMetricsDto inspections)
        {
            var plannedMinutes = operations.Sum(o => o.ActualTime); // PlannedProductionMinutes not tracked; treat ActualTime as denominator baseline
            var operatingMinutes = operations.Sum(o => o.ActualTime);
            var totalOutput = operations.Sum(o => o.OutputQty);
            var scrap = operations.Sum(o => o.ScrapQty);

            var availability = plannedMinutes > 0 ? operatingMinutes / plannedMinutes : 0m;
            var idealCycleMinutes = 1m;
            var performance = operatingMinutes > 0 ? (idealCycleMinutes * totalOutput) / operatingMinutes : 0m;
            var goodUnits = totalOutput - scrap;
            var quality = totalOutput > 0 ? goodUnits / totalOutput : 0m;
            var oee = availability * performance * quality;

            return new OeeResponseDto
            {
                Availability = Math.Round(Math.Min(availability, 1m), 4),
                Performance = Math.Round(Math.Min(performance, 1m), 4),
                Quality = Math.Round(quality, 4),
                OEE = Math.Round(Math.Min(oee, 1m), 4),
                AvailabilityPercent = Math.Round(Math.Min(availability * 100m, 100m), 2),
                PerformancePercent = Math.Round(Math.Min(performance * 100m, 100m), 2),
                QualityPercent = Math.Round(quality * 100m, 2),
                OEEPercent = Math.Round(Math.Min(oee * 100m, 100m), 2)
            };
        }

        private static YieldResponseDto CalculateYield(List<OperationMetricsDto> operations)
        {
            var totalProduced = operations.Sum(o => o.OutputQty);
            var scrap = operations.Sum(o => o.ScrapQty);
            var goodUnits = totalProduced - scrap;
            var yieldPercent = totalProduced > 0 ? (goodUnits / totalProduced) * 100m : 0m;

            return new YieldResponseDto
            {
                GoodUnits = goodUnits,
                TotalUnitsProduced = totalProduced,
                YieldPercent = Math.Round(yieldPercent, 2)
            };
        }

        private static OnTimeDeliveryResponseDto CalculateOnTimeDelivery(List<WorkOrderMetricsDto> workOrders)
        {
            // Only count closed work orders — open orders aren't "delivered" yet.
            var closed = workOrders.Where(w => w.ClosedAt.HasValue).ToList();
            var total = closed.Count;
            var onTime = closed.Count(w => w.IsOnTime);
            var percent = total > 0 ? ((decimal)onTime / total) * 100m : 0m;

            return new OnTimeDeliveryResponseDto
            {
                OrdersOnTime = onTime,
                TotalOrders = total,
                OnTimeDeliveryPercent = Math.Round(percent, 2)
            };
        }

        private static CapacityUtilizationResponseDto CalculateCapacityUtilization(List<OperationMetricsDto> operations)
        {
            // No "available capacity" data source in the producer modules; we approximate
            // by summing operation actuals. Better data can replace this when capacity feeds exist.
            var actualHours = operations.Sum(o => o.ActualTime) / 60m;
            var availableHours = actualHours; // placeholder until capacity feed is available
            return new CapacityUtilizationResponseDto
            {
                ActualHours = Math.Round(actualHours, 2),
                AvailableHours = Math.Round(availableHours, 2),
                UtilizationPercent = availableHours > 0
                    ? Math.Round(Math.Min((actualHours / availableHours) * 100m, 100m), 2)
                    : 0m
            };
        }

        // SafeAsync wraps a single upstream call so one bad service doesn't blow up the whole report.
        // The warning is recorded on the result DTO so the caller can see what was missing.
        private async Task<T?> SafeAsync<T>(Func<Task<T>> work, List<string> warnings, string label) where T : class
        {
            try
            {
                return await work();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Aggregation source {Label} failed", label);
                warnings.Add($"Failed to fetch {label}: {ex.Message}");
                return null;
            }
        }
    }
}
