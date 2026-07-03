using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ManuPlan.QualityManagement.Data;
using ManuPlan.QualityManagement.Enums;
using ManuPlan.QualityManagement.Models;
using ManuPlan.QualityManagement.Models.InterService;
using ManuPlan.QualityManagement.Repositories;
using ManuPlan.QualityManagement.Services;
using ManuPlan.QualityManagement.Services.Clients;

namespace ManuPlan.Quality.Tests;

public class NonConformanceServiceTests
{
    private readonly Mock<INonConformanceRepository> _mockRepo;
    private readonly Mock<IMaintenanceClientService> _mockMaintenanceClient;
    private readonly Mock<ILogger<NonConformanceService>> _mockLogger;
    private readonly NonConformanceService _service;

    private static readonly Guid WoId = Guid.NewGuid();
    private static readonly Guid DetectedBy = Guid.NewGuid();

    public NonConformanceServiceTests()
    {
        _mockRepo = new Mock<INonConformanceRepository>();
        _mockMaintenanceClient = new Mock<IMaintenanceClientService>();
        _mockLogger = new Mock<ILogger<NonConformanceService>>();

        _mockMaintenanceClient
            .Setup(c => c.CreateMaintenanceWOAsync(It.IsAny<InterServiceMaintenanceWODto>()))
            .ReturnsAsync(true);

        _service = new NonConformanceService(
            _mockRepo.Object,
            _mockMaintenanceClient.Object,
            _mockLogger.Object);
    }

    private static NonConformance MakeNc(Guid? id = null, NCSeverity severity = NCSeverity.Major, NCStatus status = NCStatus.Open, NCDisposition? disposition = null) => new()
    {
        NCID = id ?? Guid.NewGuid(),
        RelatedWOID = WoId,
        DetectedAt = DateTime.UtcNow,
        DetectedByFK = DetectedBy,
        Description = "Surface crack observed on batch B-001",
        Severity = severity,
        Disposition = disposition,
        CAPAJSON = "{\"action\":\"rework\"}",
        Status = status
    };

    private static CreateNonConformanceDto MakeCreateDto(NCSeverity severity = NCSeverity.Major, NCStatus status = NCStatus.Open) => new()
    {
        RelatedWOID = WoId,
        DetectedAt = DateTime.UtcNow,
        DetectedByFK = DetectedBy,
        Description = "Surface crack observed on batch B-001",
        Severity = severity,
        Disposition = null,
        CAPAJSON = "{}",
        Status = status
    };

    // ─── CreateAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnNonConformanceDto_WhenValidDto()
    {
        var ncId = Guid.NewGuid();
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<NonConformance>()))
                 .ReturnsAsync(MakeNc(ncId));

        var result = await _service.CreateAsync(MakeCreateDto());

        result.Should().NotBeNull();
        result.NCID.Should().Be(ncId);
        result.RelatedWOID.Should().Be(WoId);
        result.Severity.Should().Be(NCSeverity.Major);
        result.Status.Should().Be(NCStatus.Open);
        result.Description.Should().Be("Surface crack observed on batch B-001");
    }

    [Fact]
    public async Task CreateAsync_ShouldCallRepositoryOnce_WhenValidDto()
    {
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<NonConformance>()))
                 .ReturnsAsync(MakeNc());

        await _service.CreateAsync(MakeCreateDto());

        _mockRepo.Verify(r => r.CreateAsync(It.IsAny<NonConformance>()), Times.Once);
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNonConformanceDto_WhenNcExists()
    {
        var ncId = Guid.NewGuid();
        _mockRepo.Setup(r => r.GetByIdAsync(ncId)).ReturnsAsync(MakeNc(ncId));

        var result = await _service.GetByIdAsync(ncId);

        result.Should().NotBeNull();
        result!.NCID.Should().Be(ncId);
        result.Status.Should().Be(NCStatus.Open);
        result.Severity.Should().Be(NCSeverity.Major);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenNcNotFound()
    {
        var unknownId = Guid.NewGuid();
        _mockRepo.Setup(r => r.GetByIdAsync(unknownId)).ReturnsAsync((NonConformance?)null);

        var result = await _service.GetByIdAsync(unknownId);

        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllNonConformances()
    {
        var ncs = new List<NonConformance>
        {
            MakeNc(status: NCStatus.Open),
            MakeNc(status: NCStatus.UnderReview),
            MakeNc(status: NCStatus.Resolved, disposition: NCDisposition.Rework)
        };
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(ncs);

        var result = await _service.GetAllAsync();

        result.Should().HaveCount(3);
        result.Should().Contain(n => n.Status == NCStatus.Open);
        result.Should().Contain(n => n.Status == NCStatus.UnderReview);
        result.Should().Contain(n => n.Status == NCStatus.Resolved);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnEmptyList_WhenNoNcsExist()
    {
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<NonConformance>());

        var result = await _service.GetAllAsync();

        result.Should().BeEmpty();
    }

    // ─── UpdateAsync — Happy Path ────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ShouldReturnUpdatedDto_WhenValidDispositionProvided()
    {
        var ncId = Guid.NewGuid();
        var updatedEntity = MakeNc(ncId, status: NCStatus.Resolved, disposition: NCDisposition.Rework);
        _mockRepo.Setup(r => r.UpdateAsync(ncId, It.IsAny<NonConformance>()))
                 .ReturnsAsync(updatedEntity);

        var dto = new UpdateNonConformanceDto
        {
            RelatedWOID = WoId,
            DetectedAt = DateTime.UtcNow,
            DetectedByFK = DetectedBy,
            Description = "Surface crack — resolved by rework",
            Severity = NCSeverity.Major,
            Disposition = NCDisposition.Rework,
            CAPAJSON = "{\"action\":\"rework\",\"completedAt\":\"2025-01-10\"}",
            Status = NCStatus.Resolved
        };

        var result = await _service.UpdateAsync(ncId, dto);

        result.Should().NotBeNull();
        result!.NCID.Should().Be(ncId);
        result.Status.Should().Be(NCStatus.Resolved);
        result.Disposition.Should().Be(NCDisposition.Rework);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenNcNotFound()
    {
        var unknownId = Guid.NewGuid();
        _mockRepo.Setup(r => r.UpdateAsync(unknownId, It.IsAny<NonConformance>()))
                 .ReturnsAsync((NonConformance?)null);

        var dto = new UpdateNonConformanceDto
        {
            RelatedWOID = WoId,
            DetectedAt = DateTime.UtcNow,
            DetectedByFK = DetectedBy,
            Description = "N/A",
            Severity = NCSeverity.Minor,
            Disposition = NCDisposition.UseAsIs,
            CAPAJSON = "{}",
            Status = NCStatus.Closed
        };

        var result = await _service.UpdateAsync(unknownId, dto);

        result.Should().BeNull();
    }

    // ─── Business Rule: Resolved/Closed requires Disposition ─────────────────

    [Fact]
    public async Task UpdateAsync_ShouldThrowInvalidOperationException_WhenStatusIsResolvedAndDispositionIsNull()
    {
        var ncId = Guid.NewGuid();
        var dto = new UpdateNonConformanceDto
        {
            RelatedWOID = WoId, DetectedAt = DateTime.UtcNow, DetectedByFK = DetectedBy,
            Description = "NC without disposition", Severity = NCSeverity.Major,
            Disposition = null, CAPAJSON = "{}", Status = NCStatus.Resolved
        };

        var act = async () => await _service.UpdateAsync(ncId, dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
                 .WithMessage("*Disposition must be set*");
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowInvalidOperationException_WhenStatusIsClosedAndDispositionIsNull()
    {
        var ncId = Guid.NewGuid();
        var dto = new UpdateNonConformanceDto
        {
            RelatedWOID = WoId, DetectedAt = DateTime.UtcNow, DetectedByFK = DetectedBy,
            Description = "NC closing without disposition", Severity = NCSeverity.Minor,
            Disposition = null, CAPAJSON = "{}", Status = NCStatus.Closed
        };

        var act = async () => await _service.UpdateAsync(ncId, dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
                 .WithMessage("*Disposition must be set*");
    }

    [Fact]
    public async Task UpdateAsync_ShouldNotThrow_WhenStatusIsUnderReviewAndDispositionIsNull()
    {
        var ncId = Guid.NewGuid();
        _mockRepo.Setup(r => r.UpdateAsync(ncId, It.IsAny<NonConformance>()))
                 .ReturnsAsync(MakeNc(ncId, status: NCStatus.UnderReview));

        var dto = new UpdateNonConformanceDto
        {
            RelatedWOID = WoId, DetectedAt = DateTime.UtcNow, DetectedByFK = DetectedBy,
            Description = "Under review", Severity = NCSeverity.Minor,
            Disposition = null, CAPAJSON = "{}", Status = NCStatus.UnderReview
        };

        var act = async () => await _service.UpdateAsync(ncId, dto);

        await act.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData(NCStatus.Resolved)]
    [InlineData(NCStatus.Closed)]
    public async Task UpdateAsync_ShouldThrow_WhenTerminalStatusHasNoDisposition(NCStatus terminalStatus)
    {
        var ncId = Guid.NewGuid();
        var dto = new UpdateNonConformanceDto
        {
            RelatedWOID = WoId, DetectedAt = DateTime.UtcNow, DetectedByFK = DetectedBy,
            Description = "Test", Severity = NCSeverity.Major, Disposition = null,
            CAPAJSON = "{}", Status = terminalStatus
        };

        var act = async () => await _service.UpdateAsync(ncId, dto);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // ─── Flow 2: Quality → Maintenance (Critical NC) ─────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldCallMaintenanceClient_WhenSeverityIsCritical()
    {
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<NonConformance>()))
                 .ReturnsAsync(MakeNc(severity: NCSeverity.Critical));

        await _service.CreateAsync(MakeCreateDto(severity: NCSeverity.Critical));

        _mockMaintenanceClient.Verify(
            c => c.CreateMaintenanceWOAsync(It.IsAny<InterServiceMaintenanceWODto>()),
            Times.Once);
    }

    [Theory]
    [InlineData(NCSeverity.Major)]
    [InlineData(NCSeverity.Minor)]
    public async Task CreateAsync_ShouldNotCallMaintenanceClient_WhenSeverityIsNotCritical(NCSeverity severity)
    {
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<NonConformance>()))
                 .ReturnsAsync(MakeNc(severity: severity));

        await _service.CreateAsync(MakeCreateDto(severity: severity));

        _mockMaintenanceClient.Verify(
            c => c.CreateMaintenanceWOAsync(It.IsAny<InterServiceMaintenanceWODto>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldSendCorrectWODto_WhenSeverityIsCritical()
    {
        var ncId = Guid.NewGuid();
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<NonConformance>()))
                 .ReturnsAsync(MakeNc(ncId, severity: NCSeverity.Critical));

        InterServiceMaintenanceWODto? captured = null;
        _mockMaintenanceClient
            .Setup(c => c.CreateMaintenanceWOAsync(It.IsAny<InterServiceMaintenanceWODto>()))
            .Callback<InterServiceMaintenanceWODto>(d => captured = d)
            .ReturnsAsync(true);

        await _service.CreateAsync(MakeCreateDto(severity: NCSeverity.Critical));

        captured.Should().NotBeNull();
        captured!.Status.Should().Be("Reported");
        captured.PerformedByFK.Should().Be(DetectedBy);
        captured.Notes.Should().Contain(ncId.ToString());
    }

    [Fact]
    public async Task CreateAsync_ShouldSucceed_WhenMaintenanceClientFails_AndSeverityIsCritical()
    {
        // Inter-service failure must not break the primary Create operation
        _mockMaintenanceClient
            .Setup(c => c.CreateMaintenanceWOAsync(It.IsAny<InterServiceMaintenanceWODto>()))
            .ReturnsAsync(false);

        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<NonConformance>()))
                 .ReturnsAsync(MakeNc(severity: NCSeverity.Critical));

        var act = async () => await _service.CreateAsync(MakeCreateDto(severity: NCSeverity.Critical));

        await act.Should().NotThrowAsync();
    }
}
