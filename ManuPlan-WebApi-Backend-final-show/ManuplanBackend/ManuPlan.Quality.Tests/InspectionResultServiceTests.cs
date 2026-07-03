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

public class InspectionResultServiceTests
{
    private readonly Mock<IInspectionResultRepository> _mockResultRepo;
    private readonly Mock<INonConformanceRepository> _mockNcRepo;
    private readonly Mock<IInventoryClientService> _mockInventoryClient;
    private readonly Mock<ILogger<InspectionResultService>> _mockLogger;
    private readonly InspectionResultService _service;

    private static readonly Guid PlanId = Guid.NewGuid();
    private static readonly Guid WoId = Guid.NewGuid();
    private static readonly Guid InspectorId = Guid.NewGuid();

    public InspectionResultServiceTests()
    {
        _mockResultRepo = new Mock<IInspectionResultRepository>();
        _mockNcRepo = new Mock<INonConformanceRepository>();
        _mockInventoryClient = new Mock<IInventoryClientService>();
        _mockLogger = new Mock<ILogger<InspectionResultService>>();

        _mockNcRepo
            .Setup(r => r.CreateAsync(It.IsAny<NonConformance>()))
            .ReturnsAsync(new NonConformance { NCID = Guid.NewGuid(), RelatedWOID = WoId, Status = NCStatus.Open });

        _mockInventoryClient
            .Setup(c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()))
            .ReturnsAsync(true);

        _service = new InspectionResultService(
            _mockResultRepo.Object,
            _mockNcRepo.Object,
            _mockInventoryClient.Object,
            _mockLogger.Object);
    }

    private static InspectionResult MakeResult(Guid? id = null, InspectionVerdict verdict = InspectionVerdict.Pass) => new()
    {
        ResultID = id ?? Guid.NewGuid(),
        PlanID = PlanId,
        WOID = WoId,
        SampleID = "SAMPLE-001",
        TestResultsJSON = "{\"visual\":\"OK\"}",
        InspectorFK = InspectorId,
        InspectedAt = DateTime.UtcNow,
        Verdict = verdict,
        EvidenceURI = null,
        Status = InspectionResultStatus.Completed
    };

    private static CreateInspectionResultDto MakeCreateDto(InspectionVerdict verdict = InspectionVerdict.Pass) => new()
    {
        PlanID = PlanId,
        WOID = WoId,
        SampleID = "SAMPLE-001",
        TestResultsJSON = "{\"visual\":\"OK\"}",
        InspectorFK = InspectorId,
        InspectedAt = DateTime.UtcNow,
        Verdict = verdict,
        EvidenceURI = null,
        Status = InspectionResultStatus.Completed
    };

    // ─── CreateAsync — Happy Path (Pass) ────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnResultDto_WhenVerdictIsPass()
    {
        var resultId = Guid.NewGuid();
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(resultId, InspectionVerdict.Pass));

        var result = await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Pass));

        result.Should().NotBeNull();
        result.ResultID.Should().Be(resultId);
        result.PlanID.Should().Be(PlanId);
        result.WOID.Should().Be(WoId);
        result.Verdict.Should().Be(InspectionVerdict.Pass);
        result.Status.Should().Be(InspectionResultStatus.Completed);
    }

    // ─── Business Rule: Pass verdict must NOT create NonConformance ──────────

    [Fact]
    public async Task CreateAsync_ShouldNotCreateNonConformance_WhenVerdictIsPass()
    {
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(verdict: InspectionVerdict.Pass));

        await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Pass));

        _mockNcRepo.Verify(r => r.CreateAsync(It.IsAny<NonConformance>()), Times.Never);
    }

    // ─── Business Rule: Fail verdict MUST auto-create NonConformance ─────────

    [Fact]
    public async Task CreateAsync_ShouldCreateNonConformance_WhenVerdictIsFail()
    {
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(verdict: InspectionVerdict.Fail));

        await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Fail));

        _mockNcRepo.Verify(r => r.CreateAsync(It.IsAny<NonConformance>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnResultDto_WhenVerdictIsFail()
    {
        var resultId = Guid.NewGuid();
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(resultId, InspectionVerdict.Fail));

        var result = await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Fail));

        result.Should().NotBeNull();
        result.ResultID.Should().Be(resultId);
        result.Verdict.Should().Be(InspectionVerdict.Fail);
    }

    [Fact]
    public async Task CreateAsync_ShouldSetNcStatusToOpen_WhenAutoCreatingNonConformance()
    {
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(verdict: InspectionVerdict.Fail));

        NonConformance? capturedNc = null;
        _mockNcRepo.Setup(r => r.CreateAsync(It.IsAny<NonConformance>()))
                   .Callback<NonConformance>(nc => capturedNc = nc)
                   .ReturnsAsync((NonConformance nc) => nc);

        await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Fail));

        capturedNc.Should().NotBeNull();
        capturedNc!.Status.Should().Be(NCStatus.Open);
        capturedNc.Severity.Should().Be(NCSeverity.Major);
        capturedNc.Disposition.Should().BeNull();
        capturedNc.RelatedWOID.Should().Be(WoId);
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnResultDto_WhenResultExists()
    {
        var resultId = Guid.NewGuid();
        _mockResultRepo.Setup(r => r.GetByIdAsync(resultId)).ReturnsAsync(MakeResult(resultId));

        var result = await _service.GetByIdAsync(resultId);

        result.Should().NotBeNull();
        result!.ResultID.Should().Be(resultId);
        result.PlanID.Should().Be(PlanId);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenResultNotFound()
    {
        var unknownId = Guid.NewGuid();
        _mockResultRepo.Setup(r => r.GetByIdAsync(unknownId)).ReturnsAsync((InspectionResult?)null);

        var result = await _service.GetByIdAsync(unknownId);

        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllResults()
    {
        var results = new List<InspectionResult>
        {
            MakeResult(verdict: InspectionVerdict.Pass),
            MakeResult(verdict: InspectionVerdict.Fail),
            MakeResult(verdict: InspectionVerdict.Pass)
        };
        _mockResultRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(results);

        var result = await _service.GetAllAsync();

        result.Should().HaveCount(3);
        result.Should().Contain(r => r.Verdict == InspectionVerdict.Pass);
        result.Should().Contain(r => r.Verdict == InspectionVerdict.Fail);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnEmptyList_WhenNoResultsExist()
    {
        _mockResultRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<InspectionResult>());

        var result = await _service.GetAllAsync();

        result.Should().BeEmpty();
    }

    // ─── Theory: Verdict determines NC creation ──────────────────────────────

    [Theory]
    [InlineData(InspectionVerdict.Pass, 0)]
    [InlineData(InspectionVerdict.Fail, 1)]
    public async Task CreateAsync_ShouldCreateCorrectNumberOfNCs_BasedOnVerdict(
        InspectionVerdict verdict, int expectedNcCreations)
    {
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(verdict: verdict));

        await _service.CreateAsync(MakeCreateDto(verdict));

        _mockNcRepo.Verify(r => r.CreateAsync(It.IsAny<NonConformance>()), Times.Exactly(expectedNcCreations));
    }

    // ─── Flow 1: Quality → Inventory (on Fail verdict) ───────────────────────

    [Fact]
    public async Task CreateAsync_ShouldCallInventoryClient_WhenVerdictIsFail()
    {
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(verdict: InspectionVerdict.Fail));

        await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Fail));

        _mockInventoryClient.Verify(
            c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldNotCallInventoryClient_WhenVerdictIsPass()
    {
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(verdict: InspectionVerdict.Pass));

        await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Pass));

        _mockInventoryClient.Verify(
            c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldSendCorrectMovementDto_WhenVerdictIsFail()
    {
        var resultId = Guid.NewGuid();
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(resultId, InspectionVerdict.Fail));

        InterServiceMaterialMovementDto? captured = null;
        _mockInventoryClient
            .Setup(c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()))
            .Callback<InterServiceMaterialMovementDto>(d => captured = d)
            .ReturnsAsync(true);

        await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Fail));

        captured.Should().NotBeNull();
        captured!.Reason.Should().Be("Adjustment");
        captured.LotBatch.Should().Be("SAMPLE-001");
        captured.PerformedByFK.Should().Be(InspectorId);
        captured.ReferenceID.Should().Be(resultId);
    }

    [Fact]
    public async Task CreateAsync_ShouldSucceed_WhenInventoryClientFails_AndVerdictIsFail()
    {
        // Inter-service failure must not break the primary Create operation
        _mockInventoryClient
            .Setup(c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()))
            .ReturnsAsync(false);

        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(verdict: InspectionVerdict.Fail));

        var act = async () => await _service.CreateAsync(MakeCreateDto(InspectionVerdict.Fail));

        await act.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData(InspectionVerdict.Pass, 0)]
    [InlineData(InspectionVerdict.Fail, 1)]
    public async Task CreateAsync_ShouldCallInventoryClient_OnlyForFailVerdict(
        InspectionVerdict verdict, int expectedInventoryCalls)
    {
        _mockResultRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionResult>()))
                       .ReturnsAsync(MakeResult(verdict: verdict));

        await _service.CreateAsync(MakeCreateDto(verdict));

        _mockInventoryClient.Verify(
            c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()),
            Times.Exactly(expectedInventoryCalls));
    }
}
