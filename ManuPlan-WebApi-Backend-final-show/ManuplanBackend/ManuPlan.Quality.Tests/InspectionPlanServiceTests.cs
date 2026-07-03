using FluentAssertions;
using Moq;
using ManuPlan.QualityManagement.Data;
using ManuPlan.QualityManagement.Enums;
using ManuPlan.QualityManagement.Models;
using ManuPlan.QualityManagement.Repositories;
using ManuPlan.QualityManagement.Services;

namespace ManuPlan.Quality.Tests;

public class InspectionPlanServiceTests
{
    private readonly Mock<IInspectionPlanRepository> _mockRepo;
    private readonly InspectionPlanService _service;

    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid CreatedBy = Guid.NewGuid();

    public InspectionPlanServiceTests()
    {
        _mockRepo = new Mock<IInspectionPlanRepository>();
        _service = new InspectionPlanService(_mockRepo.Object);
    }

    private static InspectionPlan MakePlan(Guid? id = null) => new()
    {
        PlanID = id ?? Guid.NewGuid(),
        ProductID = ProductId,
        Stage = InspectionStage.Incoming,
        SamplingRuleJSON = "{\"sampleSize\":5}",
        TestsJSON = "[{\"name\":\"visual\"}]",
        CreatedByFK = CreatedBy,
        Status = InspectionPlanStatus.Active
    };

    private static CreateInspectionPlanDto MakeCreateDto() => new()
    {
        ProductID = ProductId,
        Stage = InspectionStage.Incoming,
        SamplingRuleJSON = "{\"sampleSize\":5}",
        TestsJSON = "[{\"name\":\"visual\"}]",
        CreatedByFK = CreatedBy,
        Status = InspectionPlanStatus.Active
    };

    // ─── CreateAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnInspectionPlanDto_WhenValidDto()
    {
        // Arrange
        var planId = Guid.NewGuid();
        var entity = MakePlan(planId);
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionPlan>()))
                 .ReturnsAsync(entity);

        // Act
        var result = await _service.CreateAsync(MakeCreateDto());

        // Assert
        result.Should().NotBeNull();
        result.PlanID.Should().Be(planId);
        result.ProductID.Should().Be(ProductId);
        result.Stage.Should().Be(InspectionStage.Incoming);
        result.Status.Should().Be(InspectionPlanStatus.Active);
        result.SamplingRuleJSON.Should().Be("{\"sampleSize\":5}");
    }

    [Fact]
    public async Task CreateAsync_ShouldGenerateNewPlanId_ForEveryCall()
    {
        // Arrange — the service always assigns Guid.NewGuid() to PlanID, not the caller
        var capturedEntities = new List<InspectionPlan>();
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<InspectionPlan>()))
                 .Callback<InspectionPlan>(e => capturedEntities.Add(e))
                 .ReturnsAsync((InspectionPlan e) => e);

        // Act
        await _service.CreateAsync(MakeCreateDto());
        await _service.CreateAsync(MakeCreateDto());

        // Assert
        capturedEntities.Should().HaveCount(2);
        capturedEntities[0].PlanID.Should().NotBe(capturedEntities[1].PlanID);
        capturedEntities[0].PlanID.Should().NotBe(Guid.Empty);
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnInspectionPlanDto_WhenPlanExists()
    {
        // Arrange
        var planId = Guid.NewGuid();
        _mockRepo.Setup(r => r.GetByIdAsync(planId)).ReturnsAsync(MakePlan(planId));

        // Act
        var result = await _service.GetByIdAsync(planId);

        // Assert
        result.Should().NotBeNull();
        result!.PlanID.Should().Be(planId);
        result.Stage.Should().Be(InspectionStage.Incoming);
        result.Status.Should().Be(InspectionPlanStatus.Active);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenPlanNotFound()
    {
        // Arrange
        var unknownId = Guid.NewGuid();
        _mockRepo.Setup(r => r.GetByIdAsync(unknownId)).ReturnsAsync((InspectionPlan?)null);

        // Act
        var result = await _service.GetByIdAsync(unknownId);

        // Assert
        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllInspectionPlans()
    {
        // Arrange
        var plans = new List<InspectionPlan>
        {
            MakePlan(),
            MakePlan(),
            MakePlan()
        };
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(plans);

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnEmptyList_WhenNoPlansExist()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<InspectionPlan>());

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
        var planId = Guid.NewGuid();
        var updatedEntity = new InspectionPlan
        {
            PlanID = planId,
            ProductID = ProductId,
            Stage = InspectionStage.Final,
            SamplingRuleJSON = "{\"sampleSize\":10}",
            TestsJSON = "[{\"name\":\"dimensional\"}]",
            CreatedByFK = CreatedBy,
            Status = InspectionPlanStatus.Superseded
        };
        _mockRepo.Setup(r => r.UpdateAsync(planId, It.IsAny<InspectionPlan>()))
                 .ReturnsAsync(updatedEntity);

        var dto = new UpdateInspectionPlanDto
        {
            ProductID = ProductId,
            Stage = InspectionStage.Final,
            SamplingRuleJSON = "{\"sampleSize\":10}",
            TestsJSON = "[{\"name\":\"dimensional\"}]",
            CreatedByFK = CreatedBy,
            Status = InspectionPlanStatus.Superseded
        };

        // Act
        var result = await _service.UpdateAsync(planId, dto);

        // Assert
        result.Should().NotBeNull();
        result!.PlanID.Should().Be(planId);
        result.Stage.Should().Be(InspectionStage.Final);
        result.Status.Should().Be(InspectionPlanStatus.Superseded);
        result.SamplingRuleJSON.Should().Be("{\"sampleSize\":10}");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenPlanNotFound()
    {
        // Arrange
        var unknownId = Guid.NewGuid();
        _mockRepo.Setup(r => r.UpdateAsync(unknownId, It.IsAny<InspectionPlan>()))
                 .ReturnsAsync((InspectionPlan?)null);

        // Act
        var result = await _service.UpdateAsync(unknownId, new UpdateInspectionPlanDto
        {
            ProductID = Guid.NewGuid(),
            Stage = InspectionStage.InProcess,
            SamplingRuleJSON = "{}",
            TestsJSON = "[]",
            CreatedByFK = Guid.NewGuid(),
            Status = InspectionPlanStatus.Draft
        });

        // Assert
        result.Should().BeNull();
    }
}
