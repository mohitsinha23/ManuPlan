using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services;
using ManuPlan.CSFR.Services.Clients;
using Moq;

namespace ManuPlan.CSFR.Tests
{
    public class ProductionCostServiceTests
    {
        private readonly Mock<IProductionCostRepository> _mockRepo;
        private readonly Mock<IScrapRecordRepository> _mockScrapRepo;
        private readonly Mock<IWorkOrderClient> _mockWoClient;
        private readonly ProductionCostService _service;

        public ProductionCostServiceTests()
        {
            _mockRepo = new Mock<IProductionCostRepository>();
            _mockScrapRepo = new Mock<IScrapRecordRepository>();
            _mockWoClient = new Mock<IWorkOrderClient>();
            _service = new ProductionCostService(
                _mockRepo.Object,
                _mockScrapRepo.Object,
                _mockWoClient.Object);
        }

        // ── CREATE — Happy Path ──
        [Fact]
        public async Task CreateAsync_ValidDto_AddsAndComputesTotal()
        {
            var woid = Guid.NewGuid();
            var dto = new ProductionCostCreateDto
            {
                WOID = woid,
                MaterialCost = 100m,
                LaborCost = 50m,
                OverheadCost = 25m,
                ScrapCost = 5m
            };
            _mockWoClient.Setup(c => c.ExistsAsync(woid, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(true);
            _mockRepo.Setup(r => r.AddAsync(It.IsAny<ProductionCost>()))
                     .Returns(Task.CompletedTask);

            var result = await _service.CreateAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(woid, result.WOID);
            Assert.Equal(180m, result.TotalCost);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<ProductionCost>()), Times.Once);
        }

        // ── CREATE — Inter-service: WO not found ──
        [Fact]
        public async Task CreateAsync_WorkOrderDoesNotExist_ThrowsArgumentException()
        {
            var dto = new ProductionCostCreateDto
            {
                WOID = Guid.NewGuid(),
                MaterialCost = 100m,
                LaborCost = 50m,
                OverheadCost = 25m,
                ScrapCost = 5m
            };
            _mockWoClient.Setup(c => c.ExistsAsync(dto.WOID, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(false);

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<ProductionCost>()), Times.Never);
        }

        // ── CREATE — Negative components ──
        [Fact]
        public async Task CreateAsync_NegativeCost_ThrowsArgumentException()
        {
            var dto = new ProductionCostCreateDto
            {
                WOID = Guid.NewGuid(),
                MaterialCost = -1m,
                LaborCost = 0m,
                OverheadCost = 0m,
                ScrapCost = 0m
            };

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));
            _mockWoClient.Verify(
                c => c.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        // ── UPDATE — Not Found ──
        [Fact]
        public async Task UpdateAsync_NotFound_ReturnsFalse()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
                     .ReturnsAsync((ProductionCost?)null);

            var dto = new ProductionCostUpdateDto
            {
                MaterialCost = 1m, LaborCost = 1m, OverheadCost = 1m, ScrapCost = 1m
            };
            var result = await _service.UpdateAsync(Guid.NewGuid(), dto);

            Assert.False(result);
        }

        // ── UPDATE — Recomputes TotalCost ──
        [Fact]
        public async Task UpdateAsync_RecomputesTotal()
        {
            var id = Guid.NewGuid();
            var entity = new ProductionCost { CostID = id, WOID = Guid.NewGuid() };
            _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(entity);

            var dto = new ProductionCostUpdateDto
            {
                MaterialCost = 10m, LaborCost = 20m, OverheadCost = 30m, ScrapCost = 5m
            };
            var ok = await _service.UpdateAsync(id, dto);

            Assert.True(ok);
            Assert.Equal(65m, entity.TotalCost);
            _mockRepo.Verify(r => r.UpdateAsync(entity), Times.Once);
        }

        // ── RECALCULATE — Happy Path ──
        [Fact]
        public async Task RecalculateForWorkOrderAsync_AppliesScrapFromRepo()
        {
            var woid = Guid.NewGuid();
            var dto = new RecalculateProductionCostDto
            {
                MaterialCost = 100m, LaborCost = 50m, OverheadCost = 25m
            };
            _mockWoClient.Setup(c => c.ExistsAsync(woid, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(true);
            _mockScrapRepo.Setup(s =>
                    s.GetTotalScrapCostAsync(woid, It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                .ReturnsAsync(40m);

            var result = await _service.RecalculateForWorkOrderAsync(woid, dto);

            Assert.Equal(40m, result.ScrapCost);
            Assert.Equal(215m, result.TotalCost);
        }

        // ── RECALCULATE — WO not found ──
        [Fact]
        public async Task RecalculateForWorkOrderAsync_WorkOrderMissing_ThrowsArgumentException()
        {
            var woid = Guid.NewGuid();
            _mockWoClient.Setup(c => c.ExistsAsync(woid, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(false);

            var dto = new RecalculateProductionCostDto
            {
                MaterialCost = 1m, LaborCost = 1m, OverheadCost = 1m
            };

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.RecalculateForWorkOrderAsync(woid, dto));
            _mockScrapRepo.Verify(
                s => s.GetTotalScrapCostAsync(
                    It.IsAny<Guid?>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()),
                Times.Never);
        }
    }
}
