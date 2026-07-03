using FluentAssertions;
using Moq;
using ManuPlan.Maintenance.Data;
using ManuPlan.Maintenance.Enums;
using ManuPlan.Maintenance.Models;
using ManuPlan.Maintenance.Repositories;
using ManuPlan.Maintenance.Services;

namespace ManuPlan.Maintenance.Tests;

public class MaintenancePlanServiceTests
{
    private readonly Mock<IMaintenancePlanRepository> _mockRepo;
    private readonly MaintenancePlanService _service;

    private static readonly Guid WorkCenterId = Guid.NewGuid();

    public MaintenancePlanServiceTests()
    {
        _mockRepo = new Mock<IMaintenancePlanRepository>();
        _service = new MaintenancePlanService(_mockRepo.Object);
    }

    private static MaintenancePlan MakePlan(int id = 1, MaintenancePlanStatus status = MaintenancePlanStatus.Active) => new()
    {
        MaintID = id,
        WorkCenterID = WorkCenterId,
        FrequencyHours = 500,
        FrequencyDays = null,
        TaskListJSON = "[{\"task\":\"lubricate bearings\"}]",
        NextDueAt = DateTimeOffset.UtcNow.AddDays(7),
        Status = status,
        MaintenanceWOs = new List<MaintenanceWO>()
    };

    private static CreateMaintenancePlanDto MakeCreateDto() => new()
    {
        WorkCenterID = WorkCenterId,
        FrequencyHours = 500,
        FrequencyDays = null,
        TaskListJSON = "[{\"task\":\"lubricate bearings\"}]",
        NextDueAt = DateTimeOffset.UtcNow.AddDays(7),
        Status = MaintenancePlanStatus.Active
    };

    // ─── CreateAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnMaintenancePlanDto_WhenValidDto()
    {
        // Arrange
        var entity = MakePlan(1);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaintenancePlan>()))
                 .ReturnsAsync(entity);

        // Act
        var result = await _service.CreateAsync(MakeCreateDto());

        // Assert
        result.Should().NotBeNull();
        result.MaintID.Should().Be(1);
        result.WorkCenterID.Should().Be(WorkCenterId);
        result.FrequencyHours.Should().Be(500);
        result.FrequencyDays.Should().BeNull();
        result.Status.Should().Be(MaintenancePlanStatus.Active);
        result.TaskListJSON.Should().Be("[{\"task\":\"lubricate bearings\"}]");
    }

    [Fact]
    public async Task CreateAsync_ShouldSetActiveWOCountToZero_WhenNoPendingWOs()
    {
        // Arrange
        var entity = MakePlan(1); // MaintenanceWOs is empty list
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaintenancePlan>()))
                 .ReturnsAsync(entity);

        // Act
        var result = await _service.CreateAsync(MakeCreateDto());

        // Assert
        result.ActiveWOCount.Should().Be(0);
    }

    [Fact]
    public async Task CreateAsync_ShouldCountOnlyActiveWOs_WhenPlanHasMixedWOs()
    {
        // Arrange — 3 WOs: 1 active, 1 completed, 1 verified
        var entity = MakePlan(1);
        entity.MaintenanceWOs = new List<MaintenanceWO>
        {
            new() { MWOID = 1, Status = MaintenanceWOStatus.InProgress },
            new() { MWOID = 2, Status = MaintenanceWOStatus.Completed },
            new() { MWOID = 3, Status = MaintenanceWOStatus.Verified }
        };
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaintenancePlan>()))
                 .ReturnsAsync(entity);

        // Act
        var result = await _service.CreateAsync(MakeCreateDto());

        // Assert — Completed and Verified are excluded; only InProgress counts
        result.ActiveWOCount.Should().Be(1);
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnMaintenancePlanDto_WhenPlanExists()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(MakePlan(1));

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.MaintID.Should().Be(1);
        result.WorkCenterID.Should().Be(WorkCenterId);
        result.Status.Should().Be(MaintenancePlanStatus.Active);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenPlanNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((MaintenancePlan?)null);

        // Act
        var result = await _service.GetByIdAsync(99);

        // Assert
        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllMaintenancePlans()
    {
        // Arrange
        var plans = new List<MaintenancePlan>
        {
            MakePlan(1, MaintenancePlanStatus.Active),
            MakePlan(2, MaintenancePlanStatus.Suspended),
            MakePlan(3, MaintenancePlanStatus.Decommissioned)
        };
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(plans);

        // Act
        var result = (await _service.GetAllAsync()).ToList();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(p => p.MaintID == 1 && p.Status == MaintenancePlanStatus.Active);
        result.Should().Contain(p => p.MaintID == 2 && p.Status == MaintenancePlanStatus.Suspended);
        result.Should().Contain(p => p.MaintID == 3 && p.Status == MaintenancePlanStatus.Decommissioned);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnEmptyCollection_WhenNoPlansExist()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<MaintenancePlan>());

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().BeEmpty();
    }

    // ─── UpdateAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ShouldReturnUpdatedDto_WhenPlanExists()
    {
        // Arrange
        var existing = MakePlan(1, MaintenancePlanStatus.Active);
        var dto = new UpdateMaintenancePlanDto
        {
            WorkCenterID = WorkCenterId,
            FrequencyHours = 1000,
            FrequencyDays = 30,
            TaskListJSON = "[{\"task\":\"replace filter\"}]",
            NextDueAt = DateTimeOffset.UtcNow.AddDays(30),
            Status = MaintenancePlanStatus.Suspended
        };

        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<MaintenancePlan>()))
                 .ReturnsAsync((MaintenancePlan p) => p);

        // Act
        var result = await _service.UpdateAsync(1, dto);

        // Assert
        result.Should().NotBeNull();
        result!.FrequencyHours.Should().Be(1000);
        result.FrequencyDays.Should().Be(30);
        result.Status.Should().Be(MaintenancePlanStatus.Suspended);
        result.TaskListJSON.Should().Be("[{\"task\":\"replace filter\"}]");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenPlanNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((MaintenancePlan?)null);

        // Act
        var result = await _service.UpdateAsync(99, new UpdateMaintenancePlanDto
        {
            WorkCenterID = Guid.NewGuid(),
            TaskListJSON = "[]",
            NextDueAt = DateTimeOffset.UtcNow,
            Status = MaintenancePlanStatus.Active
        });

        // Assert
        result.Should().BeNull();
    }

    // ─── DeleteAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ShouldReturnTrue_WhenPlanExists()
    {
        // Arrange
        _mockRepo.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(1);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenPlanNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.DeleteAsync(99)).ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(99);

        // Assert
        result.Should().BeFalse();
    }
}
