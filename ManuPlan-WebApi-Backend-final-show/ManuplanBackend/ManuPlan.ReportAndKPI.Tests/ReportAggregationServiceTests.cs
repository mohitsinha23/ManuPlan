using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Services;
using ManuPlan.ReportAndKPI.Services.Clients;
using Microsoft.Extensions.Logging;
using Moq;

namespace ManuPlan.ReportAndKPI.Tests
{
    public class ReportAggregationServiceTests
    {
        private readonly Mock<IWorkExecutionClient> _we;
        private readonly Mock<IQualityMetricsClient> _qual;
        private readonly Mock<IInventoryMetricsClient> _inv;
        private readonly Mock<ICostingMetricsClient> _cost;
        private readonly ReportAggregationService _service;

        private static readonly DateTime From = new(2026, 1, 1);
        private static readonly DateTime To = new(2026, 1, 31);

        public ReportAggregationServiceTests()
        {
            _we = new Mock<IWorkExecutionClient>();
            _qual = new Mock<IQualityMetricsClient>();
            _inv = new Mock<IInventoryMetricsClient>();
            _cost = new Mock<ICostingMetricsClient>();
            _service = new ReportAggregationService(
                _we.Object,
                _qual.Object,
                _inv.Object,
                _cost.Object,
                Mock.Of<ILogger<ReportAggregationService>>());
        }

        // ── PRODUCTION ────────────────────────────────────────────

        [Fact]
        public async Task GenerateProductionAsync_AggregatesOeeYieldAndOtd_FromUpstreamData()
        {
            _we.Setup(c => c.GetOperationsAsync(null, From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<OperationMetricsDto>
                {
                    new() { ActualTime = 400m, OutputQty = 100m, ScrapQty = 5m }
                });

            _we.Setup(c => c.GetWorkOrdersAsync(null, From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<WorkOrderMetricsDto>
                {
                    new() { ClosedAt = new DateTime(2026, 1, 10), DueDate = new DateTime(2026, 1, 15), IsOnTime = true },
                    new() { ClosedAt = new DateTime(2026, 1, 20), DueDate = new DateTime(2026, 1, 15), IsOnTime = false }
                });

            _qual.Setup(c => c.GetInspectionMetricsAsync(null, From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InspectionMetricsDto { Passed = 95, TotalInspected = 100 });

            var result = await _service.GenerateProductionAsync(null, From, To);

            Assert.Empty(result.Warnings);
            Assert.Equal(95m, result.Yield.GoodUnits);
            Assert.Equal(100m, result.Yield.TotalUnitsProduced);
            Assert.Equal(95m, result.Yield.YieldPercent);
            Assert.Equal(1, result.OnTimeDelivery.OrdersOnTime);
            Assert.Equal(2, result.OnTimeDelivery.TotalOrders);
            Assert.Equal(50m, result.OnTimeDelivery.OnTimeDeliveryPercent);
            Assert.True(result.OEE.OEEPercent > 0m);
        }

        [Fact]
        public async Task GenerateProductionAsync_RecordsWarning_WhenUpstreamThrows()
        {
            _we.Setup(c => c.GetOperationsAsync(It.IsAny<Guid?>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException("Service unavailable"));
            _we.Setup(c => c.GetWorkOrdersAsync(It.IsAny<Guid?>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<WorkOrderMetricsDto>());
            _qual.Setup(c => c.GetInspectionMetricsAsync(It.IsAny<Guid?>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InspectionMetricsDto());

            var result = await _service.GenerateProductionAsync(null, From, To);

            Assert.Single(result.Warnings);
            Assert.Contains("operations", result.Warnings[0]);
            Assert.Equal(0m, result.Yield.YieldPercent);
        }

        // ── QUALITY ──────────────────────────────────────────────

        [Fact]
        public async Task GenerateQualityAsync_CombinesInspectionAndNonConformanceData()
        {
            _qual.Setup(c => c.GetInspectionMetricsAsync(null, From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InspectionMetricsDto { Passed = 80, Failed = 20, TotalInspected = 100, PassRate = 0.8m });

            _qual.Setup(c => c.GetNonConformanceMetricsAsync(From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NonConformanceMetricsDto { TotalCount = 5, CriticalCount = 1 });

            _qual.Setup(c => c.GetNonConformanceDetailsAsync(null, From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<NonConformanceDetailDto>
                {
                    new() { NonConformanceId = Guid.NewGuid(), Description = "X" }
                });

            var result = await _service.GenerateQualityAsync(null, From, To);

            Assert.Equal(0.8m, result.Inspections.PassRate);
            Assert.Equal(5, result.NonConformances.TotalCount);
            Assert.Single(result.NonConformanceDetails);
            Assert.Empty(result.Warnings);
        }

        // ── INVENTORY ────────────────────────────────────────────

        [Fact]
        public async Task GenerateInventoryAsync_CountsStockOutsAndBelowReorder()
        {
            _inv.Setup(c => c.GetInventoryLevelsAsync(To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<InventoryLevelDto>
                {
                    new() { IsStockOut = true, IsBelowReorderPoint = true },
                    new() { IsStockOut = false, IsBelowReorderPoint = true },
                    new() { IsStockOut = false, IsBelowReorderPoint = false }
                });

            _inv.Setup(c => c.GetMovementMetricsAsync(From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MaterialMovementMetricsDto { TotalMovements = 10 });

            _inv.Setup(c => c.GetCycleCountsAsync(From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<CycleCountMetricsDto>
                {
                    new() { Discrepancy = 2m },
                    new() { Discrepancy = -4m }
                });

            var result = await _service.GenerateInventoryAsync(From, To);

            Assert.Equal(3, result.InventoryLevelCount);
            Assert.Equal(1, result.StockOutCount);
            Assert.Equal(2, result.BelowReorderPointCount);
            Assert.Equal(10, result.Movements.TotalMovements);
            Assert.Equal(2, result.CycleCountSampleCount);
            Assert.Equal(-1m, result.AverageDiscrepancy); // (2 + -4) / 2 = -1
        }

        // ── FINANCE ──────────────────────────────────────────────

        [Fact]
        public async Task GenerateFinanceAsync_PassesThroughCostingSummaries()
        {
            _cost.Setup(c => c.GetScrapRateAsync(From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ScrapRateMetricsDto { TotalScrapCost = 100m, TotalProductionCost = 1000m, ScrapRatePercent = 10m });

            _cost.Setup(c => c.GetCostSummaryAsync(From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CostSummaryMetricsDto { TotalCost = 1000m, RecordCount = 5 });

            var result = await _service.GenerateFinanceAsync(From, To);

            Assert.Equal(10m, result.ScrapRate.ScrapRatePercent);
            Assert.Equal(1000m, result.CostSummary.TotalCost);
            Assert.Empty(result.Warnings);
        }

        [Fact]
        public async Task GenerateFinanceAsync_RecordsWarning_WhenCostingScrapFails()
        {
            _cost.Setup(c => c.GetScrapRateAsync(From, To, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException("502"));
            _cost.Setup(c => c.GetCostSummaryAsync(From, To, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CostSummaryMetricsDto());

            var result = await _service.GenerateFinanceAsync(From, To);

            Assert.Single(result.Warnings);
            Assert.Contains("costing-scrap-rate", result.Warnings[0]);
        }
    }
}
