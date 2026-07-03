using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Models;
using ManuPlan.ReportAndKPI.Repositories;
using ManuPlan.ReportAndKPI.Services;
using ManuPlan.ReportAndKPI.Services.Clients;
using Moq;

namespace ManuPlan.ReportAndKPI.Tests
{
    public class AuditPackageServiceTests
    {
        private readonly Mock<IAuditPackageRepository> _mockRepo;
        private readonly Mock<IAuditService> _mockAudit;
        private readonly AuditPackageService _service;

        public AuditPackageServiceTests()
        {
            _mockRepo = new Mock<IAuditPackageRepository>();
            _mockAudit = new Mock<IAuditService>();
            _service = new AuditPackageService(_mockRepo.Object, _mockAudit.Object);
        }

        // ── GET ALL ──
        [Fact]
        public async Task GetAllAsync_ReturnsData()
        {
            var packages = new List<AuditPackage>
            {
                new()
                {
                    PackageID = Guid.NewGuid(),
                    PeriodStart = DateTime.UtcNow.AddMonths(-1),
                    PeriodEnd = DateTime.UtcNow,
                    ContentsJSON = "{\"reports\":3}",
                    GeneratedAt = DateTime.UtcNow,
                    PackageURI = "https://x/a.zip"
                }
            };
            _mockRepo.Setup(r => r.GetAllAsync(null, null)).ReturnsAsync(packages);

            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.Single(result);
        }

        // ── GET ALL — passes date filters through ──
        [Fact]
        public async Task GetAllAsync_PassesDateFiltersToRepository()
        {
            var from = DateTime.UtcNow.AddDays(-30);
            var to = DateTime.UtcNow;
            _mockRepo.Setup(r => r.GetAllAsync(from, to)).ReturnsAsync(new List<AuditPackage>());

            await _service.GetAllAsync(from, to);

            _mockRepo.Verify(r => r.GetAllAsync(from, to), Times.Once);
        }

        // ── GET BY ID — Not Found ──
        [Fact]
        public async Task GetByIdAsync_NotFound_ReturnsNull()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((AuditPackage?)null);

            var result = await _service.GetByIdAsync(Guid.NewGuid());

            Assert.Null(result);
        }

        // ── CREATE — Happy path ──
        [Fact]
        public async Task CreateAsync_BuildsEntityAndDelegatesToRepo()
        {
            var dto = new AuditPackageCreateDto
            {
                PeriodStart = new DateTime(2026, 1, 1),
                PeriodEnd = new DateTime(2026, 3, 31),
                ContentsJSON = "{\"reports\":7,\"kpis\":12}",
                PackageURI = "https://x/q1.zip"
            };
            _mockRepo.Setup(r => r.AddAsync(It.IsAny<AuditPackage>()))
                .ReturnsAsync((AuditPackage p) => p);

            var result = await _service.CreateAsync(dto);

            Assert.NotNull(result);
            Assert.NotEqual(Guid.Empty, result.PackageID);
            Assert.Equal(dto.PeriodStart, result.PeriodStart);
            Assert.Equal(dto.PeriodEnd, result.PeriodEnd);
            Assert.Equal(dto.ContentsJSON, result.ContentsJSON);
            Assert.Equal(dto.PackageURI, result.PackageURI);
            _mockRepo.Verify(r => r.AddAsync(It.Is<AuditPackage>(p =>
                p.ContentsJSON == dto.ContentsJSON &&
                p.PackageURI == dto.PackageURI)), Times.Once);
        }

        // ── UPDATE — Not Found ──
        [Fact]
        public async Task UpdateAsync_NotFound_ReturnsFalse()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((AuditPackage?)null);
            var dto = new AuditPackageUpdateDto
            {
                PeriodStart = DateTime.UtcNow,
                PeriodEnd = DateTime.UtcNow.AddDays(1),
                ContentsJSON = "{}",
                PackageURI = ""
            };

            var ok = await _service.UpdateAsync(Guid.NewGuid(), dto);

            Assert.False(ok);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<AuditPackage>()), Times.Never);
        }

        // ── UPDATE — Happy path mutates and persists ──
        [Fact]
        public async Task UpdateAsync_PackageExists_MutatesAndPersists()
        {
            var id = Guid.NewGuid();
            var existing = new AuditPackage
            {
                PackageID = id,
                PeriodStart = new DateTime(2025, 10, 1),
                PeriodEnd = new DateTime(2025, 12, 31),
                ContentsJSON = "{\"old\":true}",
                PackageURI = "old"
            };
            _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
            _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<AuditPackage>())).Returns(Task.CompletedTask);

            var dto = new AuditPackageUpdateDto
            {
                PeriodStart = new DateTime(2026, 1, 1),
                PeriodEnd = new DateTime(2026, 3, 31),
                ContentsJSON = "{\"new\":true}",
                PackageURI = "new"
            };
            var ok = await _service.UpdateAsync(id, dto);

            Assert.True(ok);
            Assert.Equal(dto.PeriodStart, existing.PeriodStart);
            Assert.Equal(dto.PeriodEnd, existing.PeriodEnd);
            Assert.Equal(dto.ContentsJSON, existing.ContentsJSON);
            Assert.Equal(dto.PackageURI, existing.PackageURI);
            _mockRepo.Verify(r => r.UpdateAsync(existing), Times.Once);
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
