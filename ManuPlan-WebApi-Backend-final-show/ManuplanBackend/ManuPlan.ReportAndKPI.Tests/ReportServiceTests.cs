using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Enums;
using ManuPlan.ReportAndKPI.Models;
using ManuPlan.ReportAndKPI.Repositories;
using ManuPlan.ReportAndKPI.Services;
using ManuPlan.ReportAndKPI.Services.Clients;
using Moq;

namespace ManuPlan.ReportAndKPI.Tests
{
    public class ReportServiceTests
    {
        private readonly Mock<IReportRepository> _mockRepo;
        private readonly Mock<IUserClient> _mockUserClient;
        private readonly Mock<IAuditService> _mockAudit;
        private readonly ReportService _service;

        public ReportServiceTests()
        {
            _mockRepo = new Mock<IReportRepository>();
            _mockUserClient = new Mock<IUserClient>();
            _mockAudit = new Mock<IAuditService>();
            _service = new ReportService(_mockRepo.Object, _mockUserClient.Object, _mockAudit.Object);
        }

        // ── GET ALL — enriches with user names, batches distinct lookups ──
        [Fact]
        public async Task GetAllAsync_EnrichesEachReportWithUserName()
        {
            var userA = Guid.NewGuid();
            var userB = Guid.NewGuid();
            var reports = new List<Report>
            {
                new() { ReportID = Guid.NewGuid(), Scope = ReportScope.Production, GeneratedByFK = userA },
                new() { ReportID = Guid.NewGuid(), Scope = ReportScope.Quality,    GeneratedByFK = userB },
                new() { ReportID = Guid.NewGuid(), Scope = ReportScope.Finance,    GeneratedByFK = userA }, // duplicate
            };

            _mockRepo.Setup(r => r.GetAllAsync(null, null, null)).ReturnsAsync(reports);
            _mockUserClient.Setup(c => c.GetByIdAsync(userA, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExternalUserDto { UserID = userA, FullName = "Alice Admin" });
            _mockUserClient.Setup(c => c.GetByIdAsync(userB, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExternalUserDto { UserID = userB, FullName = "Bob Auditor" });

            var result = (await _service.GetAllAsync()).ToList();

            Assert.Equal(3, result.Count);
            Assert.Equal("Alice Admin", result[0].GeneratedByName);
            Assert.Equal("Bob Auditor", result[1].GeneratedByName);
            Assert.Equal("Alice Admin", result[2].GeneratedByName);

            // batching: each distinct user must be fetched exactly once
            _mockUserClient.Verify(c => c.GetByIdAsync(userA, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserClient.Verify(c => c.GetByIdAsync(userB, It.IsAny<CancellationToken>()), Times.Once);
        }

        // ── GET ALL — IAM down → "Unknown" (no throw) ──
        [Fact]
        public async Task GetAllAsync_UserLookupReturnsNull_FallsBackToUnknown()
        {
            var userId = Guid.NewGuid();
            var reports = new List<Report>
            {
                new() { ReportID = Guid.NewGuid(), Scope = ReportScope.Inventory, GeneratedByFK = userId }
            };

            _mockRepo.Setup(r => r.GetAllAsync(null, null, null)).ReturnsAsync(reports);
            _mockUserClient.Setup(c => c.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((ExternalUserDto?)null);

            var result = (await _service.GetAllAsync()).ToList();

            Assert.Single(result);
            Assert.Equal("Unknown", result[0].GeneratedByName);
        }

        // ── GET BY ID — Not Found ──
        [Fact]
        public async Task GetByIdAsync_NotFound_ReturnsNull()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Report?)null);

            var result = await _service.GetByIdAsync(Guid.NewGuid());

            Assert.Null(result);
            _mockUserClient.Verify(
                c => c.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        // ── GET BY ID — populates GeneratedByName ──
        [Fact]
        public async Task GetByIdAsync_ReportExists_ReturnsDtoWithUserName()
        {
            var reportId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var report = new Report
            {
                ReportID = reportId,
                Scope = ReportScope.Production,
                GeneratedByFK = userId,
                GeneratedAt = DateTime.UtcNow,
                ParametersJSON = "{}",
                MetricsJSON = "{}",
                ReportURI = "https://x/r.pdf"
            };
            _mockRepo.Setup(r => r.GetByIdAsync(reportId)).ReturnsAsync(report);
            _mockUserClient.Setup(c => c.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExternalUserDto { UserID = userId, FullName = "Tarun Singh" });

            var result = await _service.GetByIdAsync(reportId);

            Assert.NotNull(result);
            Assert.Equal(reportId, result!.ReportID);
            Assert.Equal("Tarun Singh", result.GeneratedByName);
        }

        // ── GET BY ID — IAM call fails → "Unknown" ──
        [Fact]
        public async Task GetByIdAsync_UserLookupFails_ReturnsUnknown()
        {
            var report = new Report
            {
                ReportID = Guid.NewGuid(),
                GeneratedByFK = Guid.NewGuid(),
                Scope = ReportScope.Quality
            };
            _mockRepo.Setup(r => r.GetByIdAsync(report.ReportID)).ReturnsAsync(report);
            _mockUserClient.Setup(c => c.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ExternalUserDto?)null);

            var result = await _service.GetByIdAsync(report.ReportID);

            Assert.NotNull(result);
            Assert.Equal("Unknown", result!.GeneratedByName);
        }

        // ── CREATE — Inter-service: User not found ──
        [Fact]
        public async Task CreateAsync_UserDoesNotExist_ThrowsArgumentException()
        {
            var dto = new ReportCreateDto
            {
                Scope = ReportScope.Production,
                ParametersJSON = "{}",
                MetricsJSON = "{}",
                GeneratedByFK = Guid.NewGuid(),
                ReportURI = "https://x/r.pdf"
            };
            _mockUserClient.Setup(c => c.ExistsAsync(dto.GeneratedByFK, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var ex = await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));
            Assert.Contains("User not found", ex.Message);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<Report>()), Times.Never);
        }

        // ── CREATE — Happy path ──
        [Fact]
        public async Task CreateAsync_ValidDto_PersistsAndReturnsResponseWithUserName()
        {
            var userId = Guid.NewGuid();
            var dto = new ReportCreateDto
            {
                Scope = ReportScope.Finance,
                ParametersJSON = "{\"q\":1}",
                MetricsJSON = "{\"x\":2}",
                GeneratedByFK = userId,
                ReportURI = "https://x/r.pdf"
            };
            _mockUserClient.Setup(c => c.ExistsAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            _mockUserClient.Setup(c => c.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExternalUserDto { UserID = userId, FullName = "Tarun Singh" });
            _mockRepo.Setup(r => r.AddAsync(It.IsAny<Report>()))
                .ReturnsAsync((Report r) => r);

            var result = await _service.CreateAsync(dto);

            Assert.NotNull(result);
            Assert.NotEqual(Guid.Empty, result.ReportID);
            Assert.Equal(userId, result.GeneratedByFK);
            Assert.Equal("Tarun Singh", result.GeneratedByName);
            Assert.Equal(ReportScope.Finance, result.Scope);
            _mockRepo.Verify(r => r.AddAsync(It.Is<Report>(rr =>
                rr.GeneratedByFK == userId &&
                rr.Scope == ReportScope.Finance &&
                rr.ParametersJSON == "{\"q\":1}")), Times.Once);
        }

        // ── UPDATE — Not Found ──
        [Fact]
        public async Task UpdateAsync_NotFound_ReturnsFalse()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Report?)null);
            var dto = new ReportUpdateDto
            {
                Scope = ReportScope.Production,
                ParametersJSON = "{}",
                MetricsJSON = "{}",
                ReportURI = ""
            };

            var result = await _service.UpdateAsync(Guid.NewGuid(), dto);

            Assert.False(result);
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Report>()), Times.Never);
        }

        // ── UPDATE — Happy path, mutates and persists ──
        [Fact]
        public async Task UpdateAsync_ReportExists_MutatesAndPersists()
        {
            var id = Guid.NewGuid();
            var existing = new Report
            {
                ReportID = id,
                Scope = ReportScope.Production,
                ParametersJSON = "{\"old\":true}",
                MetricsJSON = "{}",
                GeneratedByFK = Guid.NewGuid(),
                ReportURI = "old"
            };
            _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
            _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<Report>())).Returns(Task.CompletedTask);

            var dto = new ReportUpdateDto
            {
                Scope = ReportScope.Inventory,
                ParametersJSON = "{\"new\":true}",
                MetricsJSON = "{\"m\":9}",
                ReportURI = "new"
            };

            var ok = await _service.UpdateAsync(id, dto);

            Assert.True(ok);
            Assert.Equal(ReportScope.Inventory, existing.Scope);
            Assert.Equal("{\"new\":true}", existing.ParametersJSON);
            Assert.Equal("{\"m\":9}", existing.MetricsJSON);
            Assert.Equal("new", existing.ReportURI);
            _mockRepo.Verify(r => r.UpdateAsync(existing), Times.Once);
        }

        // ── UPDATE — does NOT re-validate user (FK isn't in update DTO) ──
        [Fact]
        public async Task UpdateAsync_DoesNotCallUserClient()
        {
            var id = Guid.NewGuid();
            var existing = new Report { ReportID = id, GeneratedByFK = Guid.NewGuid() };
            _mockRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(existing);
            _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<Report>())).Returns(Task.CompletedTask);

            var dto = new ReportUpdateDto
            {
                Scope = ReportScope.Quality,
                ParametersJSON = "{}",
                MetricsJSON = "{}",
                ReportURI = ""
            };
            await _service.UpdateAsync(id, dto);

            _mockUserClient.Verify(
                c => c.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _mockUserClient.Verify(
                c => c.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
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
