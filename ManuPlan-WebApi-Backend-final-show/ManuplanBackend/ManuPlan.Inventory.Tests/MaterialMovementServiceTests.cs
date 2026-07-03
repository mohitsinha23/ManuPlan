using FluentAssertions;
using Moq;
using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Enums;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services;

namespace ManuPlan.Inventory.Tests;

public class MaterialMovementServiceTests
{
    private readonly Mock<IMaterialMovementRepository> _mockRepo;
    private readonly MaterialMovementService _service;

    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    public MaterialMovementServiceTests()
    {
        _mockRepo = new Mock<IMaterialMovementRepository>();
        _service = new MaterialMovementService(_mockRepo.Object);
    }

    private static MaterialMovement MakeMovement(int id = 1, MaterialMovementStatus status = MaterialMovementStatus.Posted) => new()
    {
        MoveID = id,
        ProductID = ProductId,
        FromLocationID = 1,
        ToLocationID = 2,
        FromLocation = new Location { LocationID = 1, Name = "Warehouse A", Type = LocationType.Warehouse, Status = LocationStatus.Active },
        ToLocation = new Location { LocationID = 2, Name = "Store B", Type = LocationType.Store, Status = LocationStatus.Active },
        LotBatch = "LOT-001",
        Quantity = 50m,
        PerformedByFK = UserId,
        PerformedAt = DateTimeOffset.UtcNow,
        Reason = MaterialMovementReason.Transfer,
        Status = status
    };

    private static CreateMaterialMovementDto MakeCreateDto(int? fromLocation = 1, int? toLocation = 2) => new()
    {
        ProductID = ProductId,
        FromLocationID = fromLocation,
        ToLocationID = toLocation,
        LotBatch = "LOT-001",
        Quantity = 50m,
        PerformedByFK = UserId,
        Reason = MaterialMovementReason.Transfer
    };

    // ─── CreateAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnMovementDto_WhenValidDto()
    {
        // Arrange
        var dto = MakeCreateDto();
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaterialMovement>()))
                 .ReturnsAsync(MakeMovement());

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.MoveID.Should().Be(1);
        result.ProductID.Should().Be(ProductId);
        result.LotBatch.Should().Be("LOT-001");
        result.Quantity.Should().Be(50m);
        result.FromLocationName.Should().Be("Warehouse A");
        result.ToLocationName.Should().Be("Store B");
    }

    [Fact]
    public async Task CreateAsync_ShouldAlwaysSetStatusToPosted_RegardlessOfInput()
    {
        // Arrange — caller cannot supply status; service enforces Posted
        var dto = MakeCreateDto();
        MaterialMovement? captured = null;
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaterialMovement>()))
                 .Callback<MaterialMovement>(m => captured = m)
                 .ReturnsAsync((MaterialMovement m) => m);

        // Act
        await _service.CreateAsync(dto);

        // Assert
        captured.Should().NotBeNull();
        captured!.Status.Should().Be(MaterialMovementStatus.Posted);
    }

    [Fact]
    public async Task CreateAsync_ShouldSetPerformedAtToUtcNow_WhenPerformedAtNotProvided()
    {
        // Arrange
        var dto = MakeCreateDto();
        dto.PerformedAt = null; // explicitly omitted
        MaterialMovement? captured = null;
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaterialMovement>()))
                 .Callback<MaterialMovement>(m => captured = m)
                 .ReturnsAsync((MaterialMovement m) => m);

        var before = DateTimeOffset.UtcNow;

        // Act
        await _service.CreateAsync(dto);

        var after = DateTimeOffset.UtcNow;

        // Assert
        captured!.PerformedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task CreateAsync_ShouldUseProvidedPerformedAt_WhenExplicitlySet()
    {
        // Arrange
        var fixedTime = new DateTimeOffset(2025, 1, 15, 10, 0, 0, TimeSpan.Zero);
        var dto = MakeCreateDto();
        dto.PerformedAt = fixedTime;
        MaterialMovement? captured = null;
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaterialMovement>()))
                 .Callback<MaterialMovement>(m => captured = m)
                 .ReturnsAsync((MaterialMovement m) => m);

        // Act
        await _service.CreateAsync(dto);

        // Assert
        captured!.PerformedAt.Should().Be(fixedTime);
    }

    [Fact]
    public async Task CreateAsync_ShouldSucceed_WhenFromLocationIsNull_GoodsReceipt()
    {
        // Arrange — GoodsReceipt: no source location (material arrives from supplier)
        var dto = MakeCreateDto(fromLocation: null, toLocation: 1);
        dto.Reason = MaterialMovementReason.GoodsReceipt;
        var movement = MakeMovement();
        movement.FromLocationID = null;
        movement.FromLocation = null;
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<MaterialMovement>()))
                 .ReturnsAsync(movement);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.FromLocationID.Should().BeNull();
        result.FromLocationName.Should().BeNull();
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnMovementDto_WhenMovementExists()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(MakeMovement(1));

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.MoveID.Should().Be(1);
        result.Status.Should().Be(MaterialMovementStatus.Posted);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenMovementNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((MaterialMovement?)null);

        // Act
        var result = await _service.GetByIdAsync(99);

        // Assert
        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllMovements()
    {
        // Arrange
        var movements = new List<MaterialMovement>
        {
            MakeMovement(1),
            MakeMovement(2)
        };
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(movements);

        // Act
        var result = (await _service.GetAllAsync()).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(m => m.MoveID == 1);
        result.Should().Contain(m => m.MoveID == 2);
    }

    // ─── ReverseAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task ReverseAsync_ShouldReturnReversedMovementDto_WhenMovementExists()
    {
        // Arrange
        var reversedMovement = MakeMovement(1, MaterialMovementStatus.Reversed);
        _mockRepo.Setup(r => r.ReverseAsync(1)).ReturnsAsync(reversedMovement);

        // Act
        var result = await _service.ReverseAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.MoveID.Should().Be(1);
        result.Status.Should().Be(MaterialMovementStatus.Reversed);
    }

    [Fact]
    public async Task ReverseAsync_ShouldReturnNull_WhenMovementNotFoundOrAlreadyReversed()
    {
        // Arrange — repository returns null for not-found or already-reversed
        _mockRepo.Setup(r => r.ReverseAsync(99)).ReturnsAsync((MaterialMovement?)null);

        // Act
        var result = await _service.ReverseAsync(99);

        // Assert
        result.Should().BeNull();
    }

    // ─── GetByLotBatchAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task GetByLotBatchAsync_ShouldReturnAllMovementsForLot_WhenLotExists()
    {
        // Arrange
        var movements = new List<MaterialMovement>
        {
            MakeMovement(1),
            MakeMovement(2)
        };
        _mockRepo.Setup(r => r.GetByLotBatchAsync("LOT-001")).ReturnsAsync(movements);

        // Act
        var result = (await _service.GetByLotBatchAsync("LOT-001")).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().AllSatisfy(m => m.LotBatch.Should().Be("LOT-001"));
    }

    [Fact]
    public async Task GetByLotBatchAsync_ShouldReturnEmptyCollection_WhenLotNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByLotBatchAsync("UNKNOWN")).ReturnsAsync(new List<MaterialMovement>());

        // Act
        var result = await _service.GetByLotBatchAsync("UNKNOWN");

        // Assert
        result.Should().BeEmpty();
    }
}
