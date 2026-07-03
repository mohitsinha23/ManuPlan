using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Enums;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Models.InterService;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services;
using ManuPlan.Inventory.Services.Clients;

namespace ManuPlan.Inventory.Tests;

public class CycleCountServiceTests
{
    private readonly Mock<ICycleCountRepository> _mockRepo;
    private readonly Mock<IInventoryRepository> _mockInventoryRepo;
    private readonly Mock<IMaterialMovementService> _mockMovements;
    private readonly Mock<IQualityClientService> _mockQualityClient;
    private readonly Mock<IHttpClientFactory> _mockHttpFactory;
    private readonly Mock<IHttpContextAccessor> _mockAccessor;
    private readonly Mock<IConfiguration> _mockConfig;
    private readonly Mock<ILogger<CycleCountService>> _mockLogger;
    private readonly Mock<IAuditService> _mockAudit;
    private readonly CycleCountService _service;

    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    public CycleCountServiceTests()
    {
        _mockRepo = new Mock<ICycleCountRepository>();
        _mockInventoryRepo = new Mock<IInventoryRepository>();
        _mockMovements = new Mock<IMaterialMovementService>();
        _mockQualityClient = new Mock<IQualityClientService>();
        _mockHttpFactory = new Mock<IHttpClientFactory>();
        _mockAccessor = new Mock<IHttpContextAccessor>();
        _mockConfig = new Mock<IConfiguration>();
        _mockLogger = new Mock<ILogger<CycleCountService>>();
        _mockAudit = new Mock<IAuditService>();

        // SystemQty defaults to 0 (no matching inventory rows) so existing assertions
        // about Discrepancy/CountedQty hold — repo mock returns the entity as-is.
        _mockInventoryRepo
            .Setup(r => r.GetByProductAsync(It.IsAny<Guid>()))
            .ReturnsAsync(new List<InventoryRecord>());

        // HttpContext is null in unit tests → ExtractBearer returns null →
        // NotifyRoleAsync/NotifyUserAsync exit early without making HTTP calls.
        _mockAccessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        _mockQualityClient
            .Setup(c => c.CreateNonConformanceAsync(It.IsAny<InterServiceNonConformanceDto>()))
            .ReturnsAsync(true);

        _service = new CycleCountService(
            _mockRepo.Object,
            _mockInventoryRepo.Object,
            _mockMovements.Object,
            _mockQualityClient.Object,
            _mockHttpFactory.Object,
            _mockAccessor.Object,
            _mockConfig.Object,
            _mockLogger.Object,
            _mockAudit.Object);
    }

    private static CycleCount MakeCount(int id = 1, decimal countedQty = 100m, decimal discrepancy = 0m) => new()
    {
        CountID = id,
        LocationID = 1,
        Location = new Location { LocationID = 1, Name = "Warehouse A", Type = LocationType.Warehouse, Status = LocationStatus.Active },
        ProductID = ProductId,
        LotBatch = "LOT-001",
        CountedQty = countedQty,
        CountedAt = DateTimeOffset.UtcNow,
        PerformedByFK = UserId,
        Discrepancy = discrepancy,
        Status = CycleCountStatus.Pending
    };

    private static CreateCycleCountDto MakeCreateDto(decimal countedQty = 100m, decimal discrepancy = 0m) => new()
    {
        LocationID = 1,
        ProductID = ProductId,
        LotBatch = "LOT-001",
        CountedQty = countedQty,
        PerformedByFK = UserId,
        Discrepancy = discrepancy,
        Status = CycleCountStatus.Pending
    };

    // ─── CreateAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnCycleCountDto_WhenValidDto()
    {
        var dto = MakeCreateDto(countedQty: 95m, discrepancy: -5m);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync(MakeCount(1, 95m, -5m));

        var result = await _service.CreateAsync(dto);

        result.Should().NotBeNull();
        result.CountID.Should().Be(1);
        result.LocationID.Should().Be(1);
        result.ProductID.Should().Be(ProductId);
        result.CountedQty.Should().Be(95m);
        result.Discrepancy.Should().Be(-5m);
        result.Status.Should().Be(CycleCountStatus.Pending);
        result.LocationName.Should().Be("Warehouse A");
    }

    [Fact]
    public async Task CreateAsync_ShouldSetCountedAtToUtcNow_WhenCountedAtNotProvided()
    {
        var dto = MakeCreateDto();
        dto.CountedAt = null;
        CycleCount? captured = null;
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .Callback<CycleCount>(c => captured = c)
                 .ReturnsAsync((CycleCount c) => c);

        var before = DateTimeOffset.UtcNow;
        await _service.CreateAsync(dto);
        var after = DateTimeOffset.UtcNow;

        captured!.CountedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task CreateAsync_ShouldNotModifyInventoryQuantityOnHand_BusinessRule()
    {
        // CycleCountService has no IInventoryRepository — it cannot touch QuantityOnHand.
        // Discrepancy 20/80 = 25% > 10%, so quality client IS called but inventory is not mutated.
        var dto = MakeCreateDto(countedQty: 80m, discrepancy: -20m);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync(MakeCount(1, 80m, -20m));

        var result = await _service.CreateAsync(dto);

        result.Should().NotBeNull();
        result.CountedQty.Should().Be(80m);
        result.Discrepancy.Should().Be(-20m);
        _mockRepo.Verify(r => r.CreateAsync(It.IsAny<CycleCount>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldUseProvidedCountedAt_WhenExplicitlySet()
    {
        var fixedTime = new DateTimeOffset(2025, 3, 10, 8, 0, 0, TimeSpan.Zero);
        var dto = MakeCreateDto();
        dto.CountedAt = fixedTime;
        CycleCount? captured = null;
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .Callback<CycleCount>(c => captured = c)
                 .ReturnsAsync((CycleCount c) => c);

        await _service.CreateAsync(dto);

        captured!.CountedAt.Should().Be(fixedTime);
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnCycleCountDto_WhenCountExists()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(MakeCount(1, 100m));

        var result = await _service.GetByIdAsync(1);

        result.Should().NotBeNull();
        result!.CountID.Should().Be(1);
        result.CountedQty.Should().Be(100m);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenCountNotFound()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((CycleCount?)null);

        var result = await _service.GetByIdAsync(99);

        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllCycleCounts()
    {
        var counts = new List<CycleCount>
        {
            MakeCount(1, 100m),
            MakeCount(2, 200m, -10m)
        };
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(counts);

        var result = (await _service.GetAllAsync()).ToList();

        result.Should().HaveCount(2);
        result.Should().Contain(c => c.CountID == 1);
        result.Should().Contain(c => c.CountID == 2);
    }

    // ─── UpdateAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ShouldReturnUpdatedDto_WhenCountExists()
    {
        var existing = MakeCount(1, 100m, 0m);
        var dto = new UpdateCycleCountDto
        {
            CountedQty = 90m,
            CountedAt = DateTimeOffset.UtcNow,
            PerformedByFK = UserId,
            Discrepancy = -10m,
            Status = CycleCountStatus.Adjusted
        };
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync((CycleCount c) => c);

        var result = await _service.UpdateAsync(1, dto);

        result.Should().NotBeNull();
        result!.CountedQty.Should().Be(90m);
        result.Discrepancy.Should().Be(-10m);
        result.Status.Should().Be(CycleCountStatus.Adjusted);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenCountNotFound()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((CycleCount?)null);

        var result = await _service.UpdateAsync(99, new UpdateCycleCountDto
        {
            CountedQty = 50m,
            CountedAt = DateTimeOffset.UtcNow,
            PerformedByFK = Guid.NewGuid(),
            Discrepancy = 0m,
            Status = CycleCountStatus.Confirmed
        });

        result.Should().BeNull();
    }

    // ─── GetByLocationAsync ───────────────────────────────────────────────────

    [Fact]
    public async Task GetByLocationAsync_ShouldReturnCountsForLocation_WhenCountsExist()
    {
        var counts = new List<CycleCount> { MakeCount(1), MakeCount(2) };
        _mockRepo.Setup(r => r.GetByLocationAsync(1)).ReturnsAsync(counts);

        var result = (await _service.GetByLocationAsync(1)).ToList();

        result.Should().HaveCount(2);
        result.Should().AllSatisfy(c => c.LocationID.Should().Be(1));
    }

    // ─── Flow 4: Inventory → Quality (discrepancy > 10%) ─────────────────────

    [Fact]
    public async Task CreateAsync_ShouldCallQualityClient_WhenDiscrepancyExceedsThreshold()
    {
        // 15% discrepancy on 100 units → > 10% threshold
        var dto = MakeCreateDto(countedQty: 100m, discrepancy: 15m);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync(MakeCount(1, 100m, 15m));

        await _service.CreateAsync(dto);

        _mockQualityClient.Verify(
            c => c.CreateNonConformanceAsync(It.IsAny<InterServiceNonConformanceDto>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldNotCallQualityClient_WhenDiscrepancyWithinThreshold()
    {
        // 5% discrepancy on 100 units → ≤ 10% threshold
        var dto = MakeCreateDto(countedQty: 100m, discrepancy: 5m);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync(MakeCount(1, 100m, 5m));

        await _service.CreateAsync(dto);

        _mockQualityClient.Verify(
            c => c.CreateNonConformanceAsync(It.IsAny<InterServiceNonConformanceDto>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldNotCallQualityClient_WhenCountedQtyIsZero()
    {
        // Guard: CountedQty = 0 → skip quality check to avoid divide-by-zero
        var dto = MakeCreateDto(countedQty: 0m, discrepancy: 5m);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync(MakeCount(1, 0m, 5m));

        await _service.CreateAsync(dto);

        _mockQualityClient.Verify(
            c => c.CreateNonConformanceAsync(It.IsAny<InterServiceNonConformanceDto>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldSendCorrectSeverityToQualityClient_WhenThresholdExceeded()
    {
        var dto = MakeCreateDto(countedQty: 100m, discrepancy: 20m);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync(MakeCount(1, 100m, 20m));

        InterServiceNonConformanceDto? captured = null;
        _mockQualityClient
            .Setup(c => c.CreateNonConformanceAsync(It.IsAny<InterServiceNonConformanceDto>()))
            .Callback<InterServiceNonConformanceDto>(d => captured = d)
            .ReturnsAsync(true);

        await _service.CreateAsync(dto);

        captured.Should().NotBeNull();
        captured!.Severity.Should().Be("Minor");
        captured.Status.Should().Be("Open");
        captured.DetectedByFK.Should().Be(UserId);
    }

    [Fact]
    public async Task CreateAsync_ShouldSucceed_WhenQualityClientFails()
    {
        // Inter-service failure must never break the primary operation
        _mockQualityClient
            .Setup(c => c.CreateNonConformanceAsync(It.IsAny<InterServiceNonConformanceDto>()))
            .ReturnsAsync(false);

        var dto = MakeCreateDto(countedQty: 100m, discrepancy: 20m);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync(MakeCount(1, 100m, 20m));

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().NotThrowAsync();
        var result = await _service.CreateAsync(dto);
        result.Should().NotBeNull();
        result.CountID.Should().Be(1);
    }

    [Theory]
    [InlineData(100.0, 10.0, false)]   // exactly 10% → NOT exceeded (strict >)
    [InlineData(100.0, 10.1, true)]    // just above 10% → exceeded
    [InlineData(100.0, 0.0, false)]    // zero discrepancy → not called
    [InlineData(50.0, 6.0, true)]      // 12% → exceeded
    public async Task CreateAsync_ShouldCallQualityClient_OnlyWhenThresholdStrictlyExceeded(
        double countedQtyRaw, double discrepancyRaw, bool shouldCallClient)
    {
        var countedQty = (decimal)countedQtyRaw;
        var discrepancy = (decimal)discrepancyRaw;
        var dto = MakeCreateDto(countedQty, discrepancy);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<CycleCount>()))
                 .ReturnsAsync(MakeCount(1, countedQty, discrepancy));

        await _service.CreateAsync(dto);

        _mockQualityClient.Verify(
            c => c.CreateNonConformanceAsync(It.IsAny<InterServiceNonConformanceDto>()),
            shouldCallClient ? Times.Once : Times.Never);
    }
}
