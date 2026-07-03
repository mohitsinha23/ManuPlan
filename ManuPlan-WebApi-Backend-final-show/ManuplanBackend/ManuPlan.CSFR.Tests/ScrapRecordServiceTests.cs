using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services;
using ManuPlan.CSFR.Services.Clients;
using Moq;

namespace ManuPlan.CSFR.Tests
{
    public class ScrapRecordServiceTests
    {
        private readonly Mock<IScrapRecordRepository> _mockRepo;
        private readonly Mock<IWorkOrderClient> _mockWoClient;
        private readonly Mock<IProductClient> _mockProductClient;
        private readonly Mock<IUserClient> _mockUserClient;
        private readonly ScrapRecordService _service;

        public ScrapRecordServiceTests()
        {
            _mockRepo = new Mock<IScrapRecordRepository>();
            _mockWoClient = new Mock<IWorkOrderClient>();
            _mockProductClient = new Mock<IProductClient>();
            _mockUserClient = new Mock<IUserClient>();
            _service = new ScrapRecordService(
                _mockRepo.Object,
                _mockWoClient.Object,
                _mockProductClient.Object,
                _mockUserClient.Object);
        }

        private ScrapRecordCreateDto BuildValidDto() => new ScrapRecordCreateDto
        {
            WOID         = Guid.NewGuid(),
            ProductID    = Guid.NewGuid(),
            Qty          = 5m,
            Reason       = "Material defect",
            RecordedByFK = Guid.NewGuid(),
            CostImpact   = 75m
        };

        private void SetupAllExternalIdsExist(ScrapRecordCreateDto dto)
        {
            _mockWoClient.Setup(c => c.ExistsAsync(dto.WOID, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(true);
            _mockProductClient.Setup(c => c.ExistsAsync(dto.ProductID, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(true);
            _mockUserClient.Setup(c => c.ExistsAsync(dto.RecordedByFK, It.IsAny<CancellationToken>()))
                           .ReturnsAsync(true);
        }

        // ── CREATE — Happy Path ──
        [Fact]
        public async Task CreateAsync_ValidDto_AddsAndReturnsEntity()
        {
            var dto = BuildValidDto();
            SetupAllExternalIdsExist(dto);

            var result = await _service.CreateAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(dto.WOID, result.WOID);
            Assert.Equal(dto.ProductID, result.ProductID);
            Assert.Equal(dto.Qty, result.Qty);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<ScrapRecord>()), Times.Once);
        }

        // ── CREATE — Qty <= 0 ──
        [Fact]
        public async Task CreateAsync_ZeroOrNegativeQty_ThrowsArgumentException()
        {
            var dto = BuildValidDto();
            dto.Qty = 0m;

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));
            _mockWoClient.Verify(
                c => c.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        // ── CREATE — Negative CostImpact ──
        [Fact]
        public async Task CreateAsync_NegativeCostImpact_ThrowsArgumentException()
        {
            var dto = BuildValidDto();
            dto.CostImpact = -0.01m;

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));
        }

        // ── CREATE — Inter-service: WO missing ──
        [Fact]
        public async Task CreateAsync_WorkOrderMissing_ThrowsArgumentException()
        {
            var dto = BuildValidDto();
            _mockWoClient.Setup(c => c.ExistsAsync(dto.WOID, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(false);

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));

            _mockProductClient.Verify(
                c => c.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<ScrapRecord>()), Times.Never);
        }

        // ── CREATE — Inter-service: Product missing ──
        [Fact]
        public async Task CreateAsync_ProductMissing_ThrowsArgumentException()
        {
            var dto = BuildValidDto();
            _mockWoClient.Setup(c => c.ExistsAsync(dto.WOID, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(true);
            _mockProductClient.Setup(c => c.ExistsAsync(dto.ProductID, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(false);

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));

            _mockUserClient.Verify(
                c => c.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<ScrapRecord>()), Times.Never);
        }

        // ── CREATE — Inter-service: User missing ──
        [Fact]
        public async Task CreateAsync_UserMissing_ThrowsArgumentException()
        {
            var dto = BuildValidDto();
            _mockWoClient.Setup(c => c.ExistsAsync(dto.WOID, It.IsAny<CancellationToken>()))
                         .ReturnsAsync(true);
            _mockProductClient.Setup(c => c.ExistsAsync(dto.ProductID, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(true);
            _mockUserClient.Setup(c => c.ExistsAsync(dto.RecordedByFK, It.IsAny<CancellationToken>()))
                           .ReturnsAsync(false);

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<ScrapRecord>()), Times.Never);
        }

        // ── UPDATE — Not Found ──
        [Fact]
        public async Task UpdateAsync_NotFound_ReturnsFalse()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
                     .ReturnsAsync((ScrapRecord?)null);

            var dto = new ScrapRecordUpdateDto { Qty = 1m, CostImpact = 1m };
            var result = await _service.UpdateAsync(Guid.NewGuid(), dto);

            Assert.False(result);
        }

        // ── SUMMARY BY PRODUCT ──
        [Fact]
        public async Task GetSummaryByProductAsync_GroupsAndOrders()
        {
            var p1 = Guid.NewGuid();
            var p2 = Guid.NewGuid();
            var records = new List<ScrapRecord>
            {
                new ScrapRecord { ScrapID = Guid.NewGuid(), ProductID = p1, Qty = 2m, CostImpact = 30m },
                new ScrapRecord { ScrapID = Guid.NewGuid(), ProductID = p1, Qty = 1m, CostImpact = 20m },
                new ScrapRecord { ScrapID = Guid.NewGuid(), ProductID = p2, Qty = 3m, CostImpact = 90m }
            };
            _mockRepo.Setup(r =>
                    r.GetAllAsync(null, null, It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                .ReturnsAsync(records);

            var result = (await _service.GetSummaryByProductAsync()).ToList();

            Assert.Equal(2, result.Count);
            Assert.Equal(p2, result[0].ProductID); // highest cost impact first
            Assert.Equal(90m, result[0].TotalCostImpact);
            Assert.Equal(50m, result[1].TotalCostImpact);
        }

        // ── SUMMARY BY REASON — Null reason bucket ──
        [Fact]
        public async Task GetSummaryByReasonAsync_NullOrBlankReason_BucketsAsUnspecified()
        {
            var records = new List<ScrapRecord>
            {
                new ScrapRecord { ScrapID = Guid.NewGuid(), Reason = null,    Qty = 1m, CostImpact = 10m },
                new ScrapRecord { ScrapID = Guid.NewGuid(), Reason = "   ",   Qty = 1m, CostImpact = 5m  },
                new ScrapRecord { ScrapID = Guid.NewGuid(), Reason = "Defect", Qty = 2m, CostImpact = 50m }
            };
            _mockRepo.Setup(r =>
                    r.GetAllAsync(null, null, It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
                .ReturnsAsync(records);

            var result = (await _service.GetSummaryByReasonAsync()).ToList();

            Assert.Equal(2, result.Count);
            Assert.Equal("Defect", result[0].Reason);
            Assert.Equal("(Unspecified)", result[1].Reason);
            Assert.Equal(15m, result[1].TotalCostImpact);
        }
    }
}
