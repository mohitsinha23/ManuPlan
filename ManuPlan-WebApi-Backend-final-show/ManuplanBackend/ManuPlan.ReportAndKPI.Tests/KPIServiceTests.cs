using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Models;
using ManuPlan.ReportAndKPI.Repositories;
using ManuPlan.ReportAndKPI.Services;
using ManuPlan.ReportAndKPI.Services.Clients;
using Moq;

namespace ManuPlan.ReportAndKPI.Tests
{
    public class KPIServiceTests
    {
        private readonly Mock<IKPIRepository> _mockRepo;
        private readonly Mock<IAuditService> _mockAudit;
        private readonly KPIService _service;

        public KPIServiceTests()
        {
            _mockRepo = new Mock<IKPIRepository>();
            _mockAudit = new Mock<IAuditService>();
            _service = new KPIService(_mockRepo.Object, _mockAudit.Object);
        }

        // ── GET ALL ──
        [Fact]
        public async Task GetAllAsync_ReturnsData()
        {
            var kpis = new List<KPI>
            {
                new()
                {
                    KPIID = Guid.NewGuid(),
                    Name = "OEE",
                    Definition = "Overall Equipment Effectiveness",
                    TargetValue = 0.85m,
                    CurrentValue = 0.80m,
                    ReportingPeriod = "2026-Q1"
                }
            };
            _mockRepo.Setup(r => r.GetAllAsync(null)).ReturnsAsync(kpis);

            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.Single(result);
        }

        // ── GET ALL — filter by reporting period ──
        [Fact]
        public async Task GetAllAsync_PassesPeriodFilterToRepository()
        {
            _mockRepo.Setup(r => r.GetAllAsync("2026-Q2")).ReturnsAsync(new List<KPI>());

            var result = await _service.GetAllAsync("2026-Q2");

            Assert.Empty(result);
            _mockRepo.Verify(r => r.GetAllAsync("2026-Q2"), Times.Once);
        }

        // ── GET BY ID — Not Found ──
        [Fact]
        public async Task GetByIdAsync_NotFound_ReturnsNull()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((KPI?)null);

            var result = await _service.GetByIdAsync(Guid.NewGuid());

            Assert.Null(result);
        }

        // ── CREATE — Happy path, repo receives correctly built entity ──
        [Fact]
        public async Task CreateAsync_BuildsEntityAndDelegatesToRepo()
        {
            var dto = new KPICreateDto
            {
                Name = "First Pass Yield",
                Definition = "FPY = good / total",
                TargetValue = 0.95m,
                CurrentValue = 0.90m,
                ReportingPeriod = "2026-Q1"
            };
            _mockRepo.Setup(r => r.AddAsync(It.IsAny<KPI>()))
                .ReturnsAsync((KPI k) => k);

            var result = await _service.CreateAsync(dto);

            Assert.NotNull(result);
            Assert.NotEqual(Guid.Empty, result.KPIID);
            Assert.Equal("First Pass Yield", result.Name);
            Assert.Equal(0.95m, result.TargetValue);
            Assert.Equal(0.90m, result.CurrentValue);
            _mockRepo.Verify(r => r.AddAsync(It.Is<KPI>(k =>
                k.Name == "First Pass Yield" &&
                k.ReportingPeriod == "2026-Q1")), Times.Once);
        }

        // ── UPDATE — Not Found ──
        [Fact]
        public async Task UpdateAsync_NotFound_ReturnsFalse()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((KPI?)null);
            var dto = new KPIUpdateDto
            {
                Name = "X",
                Definition = "Y",
                TargetValue = 1m,
                CurrentValue = 1m,
                ReportingPeriod = "Z"
            };

            var ok = await _service.UpdateAsync(Guid.NewGuid(), dto);

            Assert.False(ok);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<KPI>()), Times.Never);
        }

        // ── UPDATE — Happy path mutates and persists ──
        [Fact]
        public async Task UpdateAsync_KPIExists_MutatesAndPersists()
        {
            var id = Guid.NewGuid();
            var existing = new KPI
            {
                KPIID = id,
                Name = "old",
                Definition = "old def",
                TargetValue = 0.5m,
                CurrentValue = 0.4m,
                ReportingPeriod = "2025-Q4"
            };
            _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
            _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<KPI>())).Returns(Task.CompletedTask);

            var dto = new KPIUpdateDto
            {
                Name = "new",
                Definition = "new def",
                TargetValue = 0.9m,
                CurrentValue = 0.85m,
                ReportingPeriod = "2026-Q1"
            };
            var ok = await _service.UpdateAsync(id, dto);

            Assert.True(ok);
            Assert.Equal("new", existing.Name);
            Assert.Equal("new def", existing.Definition);
            Assert.Equal(0.9m, existing.TargetValue);
            Assert.Equal(0.85m, existing.CurrentValue);
            Assert.Equal("2026-Q1", existing.ReportingPeriod);
            _mockRepo.Verify(r => r.UpdateAsync(existing), Times.Once);
        }

        // ── SNAPSHOT — Not Found ──
        [Fact]
        public async Task SnapshotAsync_NotFound_ReturnsNull()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((KPI?)null);

            var result = await _service.SnapshotAsync(Guid.NewGuid(), new KPISnapshotDto { CurrentValue = 0.5m });

            Assert.Null(result);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<KPI>()), Times.Never);
        }

        // ── SNAPSHOT — updates CurrentValue + LastUpdatedAt only ──
        [Fact]
        public async Task SnapshotAsync_UpdatesCurrentValueAndTimestamp()
        {
            var id = Guid.NewGuid();
            var existing = new KPI
            {
                KPIID = id,
                Name = "OEE",
                Definition = "def",
                TargetValue = 0.85m,
                CurrentValue = 0.70m,
                ReportingPeriod = "2026-Q1",
                LastUpdatedAt = DateTime.UtcNow.AddDays(-30)
            };
            _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
            _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<KPI>())).Returns(Task.CompletedTask);

            var before = DateTime.UtcNow.AddSeconds(-1);
            var result = await _service.SnapshotAsync(id, new KPISnapshotDto { CurrentValue = 0.88m });

            Assert.NotNull(result);
            Assert.Equal(0.88m, result!.CurrentValue);
            Assert.True(result.LastUpdatedAt >= before);
            // Untouched fields stay put.
            Assert.Equal("OEE", result.Name);
            Assert.Equal(0.85m, result.TargetValue);
        }

        // ── DELETE ──
        [Fact]
        public async Task DeleteAsync_DelegatesToRepository()
        {
            var id = Guid.NewGuid();
            _mockRepo.Setup(r => r.DeleteAsync(id)).ReturnsAsync(true);

            var result = await _service.DeleteAsync(id);

            Assert.True(result);
            _mockRepo.Verify(r => r.DeleteAsync(id), Times.Once);
        }
    }
}
