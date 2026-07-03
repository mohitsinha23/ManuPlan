using ManuPlan.CSFR.Enums;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services;
using ManuPlan.CSFR.Services.Clients;
using Moq;

namespace ManuPlan.CSFR.Tests
{
    public class CostingReportServiceTests
    {
        private readonly Mock<IProductionCostRepository> _mockPcRepo;
        private readonly Mock<IScrapRecordRepository> _mockScrapRepo;
        private readonly Mock<ICostCenterRepository> _mockCcRepo;
        private readonly Mock<IWorkOrderClient> _mockWoClient;
        private readonly CostingReportService _service;

        public CostingReportServiceTests()
        {
            _mockPcRepo = new Mock<IProductionCostRepository>();
            _mockScrapRepo = new Mock<IScrapRecordRepository>();
            _mockCcRepo = new Mock<ICostCenterRepository>();
            _mockWoClient = new Mock<IWorkOrderClient>();
            _service = new CostingReportService(
                _mockPcRepo.Object,
                _mockScrapRepo.Object,
                _mockCcRepo.Object,
                _mockWoClient.Object);
        }

        // ── VARIANCE — Happy Path ──
        [Fact]
        public async Task GetVarianceAsync_ComputesVarianceAndPercent()
        {
            var woid = Guid.NewGuid();
            _mockWoClient.Setup(c => c.ExistsAsync(woid, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(true);
            _mockPcRepo.Setup(r => r.GetLatestByWorkOrderAsync(woid))
                       .ReturnsAsync(new ProductionCost
                       {
                           CostID = Guid.NewGuid(),
                           WOID = woid,
                           TotalCost = 1200m
                       });

            var result = await _service.GetVarianceAsync(woid, standardCost: 1000m);

            Assert.Equal(1000m, result.StandardCost);
            Assert.Equal(1200m, result.ActualCost);
            Assert.Equal(200m, result.Variance);
            Assert.Equal(20m, result.VariancePercent);
        }

        // ── VARIANCE — No actual cost yet ──
        [Fact]
        public async Task GetVarianceAsync_NoActualCost_ReturnsZeroActual()
        {
            var woid = Guid.NewGuid();
            _mockWoClient.Setup(c => c.ExistsAsync(woid, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(true);
            _mockPcRepo.Setup(r => r.GetLatestByWorkOrderAsync(woid))
                       .ReturnsAsync((ProductionCost?)null);

            var result = await _service.GetVarianceAsync(woid, standardCost: 500m);

            Assert.Equal(0m, result.ActualCost);
            Assert.Equal(-500m, result.Variance);
        }

        // ── VARIANCE — Standard = 0 keeps percent at 0 ──
        [Fact]
        public async Task GetVarianceAsync_ZeroStandard_PercentIsZero()
        {
            var woid = Guid.NewGuid();
            _mockWoClient.Setup(c => c.ExistsAsync(woid, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(true);
            _mockPcRepo.Setup(r => r.GetLatestByWorkOrderAsync(woid))
                       .ReturnsAsync(new ProductionCost { TotalCost = 100m });

            var result = await _service.GetVarianceAsync(woid, standardCost: 0m);

            Assert.Equal(0m, result.VariancePercent);
        }

        // ── VARIANCE — Inter-service: WO missing ──
        [Fact]
        public async Task GetVarianceAsync_WorkOrderMissing_ThrowsArgumentException()
        {
            var woid = Guid.NewGuid();
            _mockWoClient.Setup(c => c.ExistsAsync(woid, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(false);

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.GetVarianceAsync(woid, 100m));
            _mockPcRepo.Verify(r => r.GetLatestByWorkOrderAsync(It.IsAny<Guid>()), Times.Never);
        }

        // ── GL EXPORT — Skips zero-amount lines ──
        [Fact]
        public async Task GetGLExportAsync_SkipsZeroAmountLines()
        {
            var woid = Guid.NewGuid();
            var costs = new List<ProductionCost>
            {
                new ProductionCost
                {
                    CostID = Guid.NewGuid(),
                    WOID = woid,
                    MaterialCost = 100m,
                    LaborCost = 0m,
                    OverheadCost = 50m,
                    ScrapCost = 0m,
                    CalculatedAt = DateTime.UtcNow
                }
            };
            var centers = new List<CostCenter>
            {
                new CostCenter { CostCenterID = Guid.NewGuid(), Name = "Prod", Type = CostCenterType.Production, GLAccount = "5000-PROD", Status = EntityStatus.Active },
                new CostCenter { CostCenterID = Guid.NewGuid(), Name = "Sup",  Type = CostCenterType.Support,    GLAccount = "5000-SUP",  Status = EntityStatus.Active }
            };

            _mockPcRepo.Setup(r => r.GetInRangeAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                       .ReturnsAsync(costs);
            _mockCcRepo.Setup(r => r.GetAllAsync(EntityStatus.Active))
                       .ReturnsAsync(centers);

            var lines = (await _service.GetGLExportAsync()).ToList();

            // Only Material + Overhead are non-zero -> 2 lines
            Assert.Equal(2, lines.Count);
            Assert.Contains(lines, l => l.CostType == CostType.Material && l.GLAccount == "5000-PROD");
            Assert.Contains(lines, l => l.CostType == CostType.Overhead && l.GLAccount == "5000-SUP");
        }

        // ── GL EXPORT — Falls back when no matching center exists ──
        [Fact]
        public async Task GetGLExportAsync_NoCenters_UsesUnmappedLabel()
        {
            var costs = new List<ProductionCost>
            {
                new ProductionCost
                {
                    CostID = Guid.NewGuid(),
                    WOID = Guid.NewGuid(),
                    MaterialCost = 100m,
                    CalculatedAt = DateTime.UtcNow
                }
            };

            _mockPcRepo.Setup(r => r.GetInRangeAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                       .ReturnsAsync(costs);
            _mockCcRepo.Setup(r => r.GetAllAsync(EntityStatus.Active))
                       .ReturnsAsync(new List<CostCenter>());

            var lines = (await _service.GetGLExportAsync()).ToList();

            Assert.Single(lines);
            Assert.Equal("UNMAPPED-Material", lines[0].GLAccount);
        }

        // ── SCRAP RATE ──
        [Fact]
        public async Task GetScrapRateAsync_ComputesPercent()
        {
            var costs = new List<ProductionCost>
            {
                new ProductionCost { ScrapCost = 50m,  TotalCost = 500m },
                new ProductionCost { ScrapCost = 25m,  TotalCost = 500m }
            };
            _mockPcRepo.Setup(r => r.GetInRangeAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                       .ReturnsAsync(costs);

            var result = await _service.GetScrapRateAsync();

            Assert.Equal(75m, result.TotalScrapCost);
            Assert.Equal(1000m, result.TotalProductionCost);
            Assert.Equal(7.5m, result.ScrapRatePercent);
        }

        // ── SCRAP RATE — No production ──
        [Fact]
        public async Task GetScrapRateAsync_NoProduction_RateIsZero()
        {
            _mockPcRepo.Setup(r => r.GetInRangeAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                       .ReturnsAsync(new List<ProductionCost>());

            var result = await _service.GetScrapRateAsync();

            Assert.Equal(0m, result.ScrapRatePercent);
        }

        // ── COST SUMMARY ──
        [Fact]
        public async Task GetCostSummaryAsync_AggregatesAcrossRecords()
        {
            var costs = new List<ProductionCost>
            {
                new ProductionCost { MaterialCost = 100m, LaborCost = 50m, OverheadCost = 20m, ScrapCost = 5m,  TotalCost = 175m },
                new ProductionCost { MaterialCost = 200m, LaborCost = 60m, OverheadCost = 30m, ScrapCost = 10m, TotalCost = 300m }
            };
            _mockPcRepo.Setup(r => r.GetInRangeAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                       .ReturnsAsync(costs);

            var result = await _service.GetCostSummaryAsync();

            Assert.Equal(2, result.RecordCount);
            Assert.Equal(300m, result.TotalMaterialCost);
            Assert.Equal(110m, result.TotalLaborCost);
            Assert.Equal(50m, result.TotalOverheadCost);
            Assert.Equal(15m, result.TotalScrapCost);
            Assert.Equal(475m, result.TotalCost);
        }
    }
}
