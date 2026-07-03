using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ManuPlan.Maintenance.Data;
using ManuPlan.Maintenance.Enums;
using ManuPlan.Maintenance.Models;
using ManuPlan.Maintenance.Models.InterService;
using ManuPlan.Maintenance.Repositories;
using ManuPlan.Maintenance.Services;
using ManuPlan.Maintenance.Services.Clients;

namespace ManuPlan.Maintenance.Tests;

public class MaintenanceWOServiceTests
{
    private readonly Mock<IMaintenanceWORepository> _mockRepo;
    private readonly Mock<IInventoryClientService> _mockInventoryClient;
    private readonly Mock<ILogger<MaintenanceWOService>> _mockLogger;
    private readonly MaintenanceWOService _service;

    private static readonly Guid WorkCenterId = Guid.NewGuid();
    private static readonly Guid TechnicianId = Guid.NewGuid();

    public MaintenanceWOServiceTests()
    {
        _mockRepo = new Mock<IMaintenanceWORepository>();
        _mockInventoryClient = new Mock<IInventoryClientService>();
        _mockLogger = new Mock<ILogger<MaintenanceWOService>>();

        _mockInventoryClient
            .Setup(c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()))
            .ReturnsAsync(true);

        _service = new MaintenanceWOService(
            _mockRepo.Object,
            _mockInventoryClient.Object,
            _mockLogger.Object);
    }

    private static MaintenanceWO MakeWO(
        int id = 1,
        int? maintId = 1,
        MaintenanceWOStatus status = MaintenanceWOStatus.Reported,
        DateTimeOffset? startedAt = null,
        DateTimeOffset? completedAt = null) => new()
    {
        MWOID = id,
        MaintID = maintId,
        WorkCenterID = WorkCenterId,
        ReportedAt = DateTimeOffset.UtcNow.AddHours(-2),
        StartedAt = startedAt,
        CompletedAt = completedAt,
        DowntimeMinutes = completedAt.HasValue && startedAt.HasValue
            ? (int)(completedAt.Value - startedAt.Value).TotalMinutes
            : 0,
        PerformedByFK = TechnicianId,
        Status = status,
        Notes = "Routine check"
    };

    private static CreateMaintenanceWODto MakeCreateDto(int? maintId = 1) => new()
    {
        MaintID = maintId,
        WorkCenterID = WorkCenterId,
        ReportedAt = DateTimeOffset.UtcNow,
        DowntimeMinutes = 0,
        PerformedByFK = TechnicianId,
        Status = MaintenanceWOStatus.Reported,
        Notes = "Routine check"
    };

    // ─── CreateAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnMaintenanceWODto_WhenValidDto()
    {
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaintenanceWO>()))
                 .ReturnsAsync(MakeWO(1, maintId: 5));

        var result = await _service.CreateAsync(MakeCreateDto(maintId: 5));

        result.Should().NotBeNull();
        result.MWOID.Should().Be(1);
        result.MaintID.Should().Be(5);
        result.WorkCenterID.Should().Be(WorkCenterId);
        result.Status.Should().Be(MaintenanceWOStatus.Reported);
        result.IsBreakdown.Should().BeFalse();
    }

    [Fact]
    public async Task CreateAsync_ShouldSucceed_WhenMaintIdIsNull_BreakdownWO()
    {
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaintenanceWO>()))
                 .ReturnsAsync(MakeWO(2, maintId: null, status: MaintenanceWOStatus.InProgress));

        var result = await _service.CreateAsync(MakeCreateDto(maintId: null));

        result.Should().NotBeNull();
        result.MaintID.Should().BeNull();
        result.IsBreakdown.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_ShouldSetIsBreakdownTrue_WhenMaintIdIsNull()
    {
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaintenanceWO>()))
                 .ReturnsAsync(MakeWO(1, maintId: null));

        var result = await _service.CreateAsync(MakeCreateDto(maintId: null));

        result.IsBreakdown.Should().BeTrue();
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnMaintenanceWODto_WhenWOExists()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(MakeWO(1));

        var result = await _service.GetByIdAsync(1);

        result.Should().NotBeNull();
        result!.MWOID.Should().Be(1);
        result.WorkCenterID.Should().Be(WorkCenterId);
        result.Status.Should().Be(MaintenanceWOStatus.Reported);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenWONotFound()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((MaintenanceWO?)null);

        var result = await _service.GetByIdAsync(99);

        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllMaintenanceWOs()
    {
        var wos = new List<MaintenanceWO>
        {
            MakeWO(1, maintId: 1),
            MakeWO(2, maintId: null),
            MakeWO(3, maintId: 2)
        };
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(wos);

        var result = (await _service.GetAllAsync()).ToList();

        result.Should().HaveCount(3);
        result.Should().Contain(w => w.MWOID == 1 && !w.IsBreakdown);
        result.Should().Contain(w => w.MWOID == 2 && w.IsBreakdown);
    }

    // ─── CompleteAsync — Business Rules ──────────────────────────────────────

    [Fact]
    public async Task CompleteAsync_ShouldReturnCompletedDto_WhenWOExists()
    {
        var startedAt = DateTimeOffset.UtcNow.AddHours(-2);
        var completedAt = DateTimeOffset.UtcNow;
        _mockRepo.Setup(r => r.CompleteAsync(1))
                 .ReturnsAsync(MakeWO(1, status: MaintenanceWOStatus.Completed,
                     startedAt: startedAt, completedAt: completedAt));

        var result = await _service.CompleteAsync(1);

        result.Should().NotBeNull();
        result!.Status.Should().Be(MaintenanceWOStatus.Completed);
        result.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task CompleteAsync_ShouldSetCompletedAt_WhenWOExists()
    {
        var startedAt = DateTimeOffset.UtcNow.AddHours(-3);
        var completedAt = DateTimeOffset.UtcNow;
        _mockRepo.Setup(r => r.CompleteAsync(1))
                 .ReturnsAsync(MakeWO(1, status: MaintenanceWOStatus.Completed,
                     startedAt: startedAt, completedAt: completedAt));

        var before = DateTimeOffset.UtcNow.AddMinutes(-1);
        var result = await _service.CompleteAsync(1);

        result!.CompletedAt.Should().NotBeNull();
        result.CompletedAt!.Value.Should().BeOnOrAfter(before);
    }

    [Fact]
    public async Task CompleteAsync_ShouldReturnNull_WhenWONotFound()
    {
        _mockRepo.Setup(r => r.CompleteAsync(99)).ReturnsAsync((MaintenanceWO?)null);

        var result = await _service.CompleteAsync(99);

        result.Should().BeNull();
    }

    [Fact]
    public async Task CompleteAsync_ShouldReturnNull_WhenWOAlreadyCompleted()
    {
        _mockRepo.Setup(r => r.CompleteAsync(5)).ReturnsAsync((MaintenanceWO?)null);

        var result = await _service.CompleteAsync(5);

        result.Should().BeNull();
    }

    // ─── DurationMinutes Calculation ─────────────────────────────────────────

    [Fact]
    public async Task CompleteAsync_ShouldCalculateDurationMinutes_WhenStartedAtAndCompletedAtAreSet()
    {
        var startedAt = new DateTimeOffset(2025, 5, 1, 8, 0, 0, TimeSpan.Zero);
        var completedAt = new DateTimeOffset(2025, 5, 1, 10, 30, 0, TimeSpan.Zero);
        _mockRepo.Setup(r => r.CompleteAsync(1))
                 .ReturnsAsync(MakeWO(1, status: MaintenanceWOStatus.Completed,
                     startedAt: startedAt, completedAt: completedAt));

        var result = await _service.CompleteAsync(1);

        result.Should().NotBeNull();
        result!.DurationMinutes.Should().Be(150);
    }

    [Fact]
    public async Task CompleteAsync_ShouldReturnNullDurationMinutes_WhenStartedAtIsNull()
    {
        var completedAt = DateTimeOffset.UtcNow;
        _mockRepo.Setup(r => r.CompleteAsync(1))
                 .ReturnsAsync(MakeWO(1, status: MaintenanceWOStatus.Completed,
                     startedAt: null, completedAt: completedAt));

        var result = await _service.CompleteAsync(1);

        result.Should().NotBeNull();
        result!.DurationMinutes.Should().BeNull();
    }

    // ─── UpdateAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ShouldReturnUpdatedDto_WhenWOExists()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(MakeWO(1));
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<MaintenanceWO>()))
                 .ReturnsAsync((MaintenanceWO w) => w);

        var dto = new UpdateMaintenanceWODto
        {
            MaintID = 1,
            WorkCenterID = WorkCenterId,
            ReportedAt = DateTimeOffset.UtcNow.AddHours(-3),
            StartedAt = DateTimeOffset.UtcNow.AddHours(-2),
            CompletedAt = null,
            DowntimeMinutes = 0,
            PerformedByFK = TechnicianId,
            Status = MaintenanceWOStatus.InProgress,
            Notes = "Started repair"
        };

        var result = await _service.UpdateAsync(1, dto);

        result.Should().NotBeNull();
        result!.Status.Should().Be(MaintenanceWOStatus.InProgress);
        result.Notes.Should().Be("Started repair");
        result.StartedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenWONotFound()
    {
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((MaintenanceWO?)null);

        var result = await _service.UpdateAsync(99, new UpdateMaintenanceWODto
        {
            WorkCenterID = Guid.NewGuid(),
            ReportedAt = DateTimeOffset.UtcNow,
            PerformedByFK = Guid.NewGuid(),
            Status = MaintenanceWOStatus.Reported
        });

        result.Should().BeNull();
    }

    [Theory]
    [InlineData(null,  true)]
    [InlineData(10,    false)]
    public async Task CreateAsync_ShouldSetIsBreakdownCorrectly_BasedOnMaintId(int? maintId, bool expectedIsBreakdown)
    {
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaintenanceWO>()))
                 .ReturnsAsync(MakeWO(1, maintId: maintId));

        var result = await _service.CreateAsync(MakeCreateDto(maintId));

        result.IsBreakdown.Should().Be(expectedIsBreakdown);
    }

    // ─── Flow 3: Maintenance → Inventory (on WO complete) ────────────────────

    [Fact]
    public async Task CompleteAsync_ShouldCallInventoryClient_WhenWOSuccessfullyCompleted()
    {
        _mockRepo.Setup(r => r.CompleteAsync(1))
                 .ReturnsAsync(MakeWO(1, status: MaintenanceWOStatus.Completed,
                     startedAt: DateTimeOffset.UtcNow.AddHours(-1),
                     completedAt: DateTimeOffset.UtcNow));

        await _service.CompleteAsync(1);

        _mockInventoryClient.Verify(
            c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()),
            Times.Once);
    }

    [Fact]
    public async Task CompleteAsync_ShouldNotCallInventoryClient_WhenWONotFound()
    {
        _mockRepo.Setup(r => r.CompleteAsync(99)).ReturnsAsync((MaintenanceWO?)null);

        await _service.CompleteAsync(99);

        _mockInventoryClient.Verify(
            c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()),
            Times.Never);
    }

    [Fact]
    public async Task CompleteAsync_ShouldSendCorrectMovementDto_WhenWOCompleted()
    {
        _mockRepo.Setup(r => r.CompleteAsync(7))
                 .ReturnsAsync(MakeWO(7, status: MaintenanceWOStatus.Completed,
                     startedAt: DateTimeOffset.UtcNow.AddHours(-1),
                     completedAt: DateTimeOffset.UtcNow));

        InterServiceMaterialMovementDto? captured = null;
        _mockInventoryClient
            .Setup(c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()))
            .Callback<InterServiceMaterialMovementDto>(d => captured = d)
            .ReturnsAsync(true);

        await _service.CompleteAsync(7);

        captured.Should().NotBeNull();
        captured!.Reason.Should().Be("Adjustment");
        captured.LotBatch.Should().Be("MWO-7");
        captured.PerformedByFK.Should().Be(TechnicianId);
        captured.ProductID.Should().Be(WorkCenterId);
    }

    [Fact]
    public async Task CompleteAsync_ShouldSucceed_WhenInventoryClientFails()
    {
        // Inter-service failure must not break CompleteAsync
        _mockInventoryClient
            .Setup(c => c.CreateMaterialMovementAsync(It.IsAny<InterServiceMaterialMovementDto>()))
            .ReturnsAsync(false);

        _mockRepo.Setup(r => r.CompleteAsync(1))
                 .ReturnsAsync(MakeWO(1, status: MaintenanceWOStatus.Completed,
                     startedAt: DateTimeOffset.UtcNow.AddHours(-1),
                     completedAt: DateTimeOffset.UtcNow));

        var act = async () => await _service.CompleteAsync(1);

        await act.Should().NotThrowAsync();
        var result = await _service.CompleteAsync(1);
        result.Should().NotBeNull();
        result!.Status.Should().Be(MaintenanceWOStatus.Completed);
    }
}
