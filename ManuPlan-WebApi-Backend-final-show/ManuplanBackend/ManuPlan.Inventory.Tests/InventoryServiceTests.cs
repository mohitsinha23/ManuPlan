using FluentAssertions;
using Moq;
using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Enums;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services;

namespace ManuPlan.Inventory.Tests;

public class InventoryServiceTests
{
    private readonly Mock<IInventoryRepository> _mockRepo;
    private readonly InventoryService _service;

    private static readonly Guid ProductId = Guid.NewGuid();

    public InventoryServiceTests()
    {
        _mockRepo = new Mock<IInventoryRepository>();
        _service = new InventoryService(_mockRepo.Object);
    }

    private static InventoryRecord MakeRecord(int id = 1, decimal qty = 100m) => new()
    {
        InventoryID = id,
        LocationID = 1,
        Location = new Location { LocationID = 1, Name = "Warehouse A", Type = LocationType.Warehouse, Status = LocationStatus.Active },
        ProductID = ProductId,
        LotBatch = "LOT-001",
        QuantityOnHand = qty,
        QuantityReserved = 0m,
        ReorderPoint = 10m,
        LastUpdatedAt = DateTimeOffset.UtcNow
    };

    // ─── CreateAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnInventoryDto_WhenValidDto()
    {
        // Arrange
        var dto = new CreateInventoryDto
        {
            LocationID = 1,
            ProductID = ProductId,
            LotBatch = "LOT-001",
            QuantityOnHand = 100m,
            QuantityReserved = 0m,
            ReorderPoint = 10m
        };
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<InventoryRecord>()))
                 .ReturnsAsync(MakeRecord());

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.InventoryID.Should().Be(1);
        result.LocationID.Should().Be(1);
        result.ProductID.Should().Be(ProductId);
        result.LotBatch.Should().Be("LOT-001");
        result.QuantityOnHand.Should().Be(100m);
        result.LocationName.Should().Be("Warehouse A");
    }

    [Fact]
    public async Task CreateAsync_ShouldSetLastUpdatedAtToUtcNow_WhenCreating()
    {
        // Arrange
        var dto = new CreateInventoryDto { LocationID = 1, ProductID = ProductId, LotBatch = "LOT-002", QuantityOnHand = 50m };
        InventoryRecord? captured = null;
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<InventoryRecord>()))
                 .Callback<InventoryRecord>(r => captured = r)
                 .ReturnsAsync((InventoryRecord r) => r);

        var before = DateTimeOffset.UtcNow;

        // Act
        await _service.CreateAsync(dto);

        var after = DateTimeOffset.UtcNow;

        // Assert
        captured.Should().NotBeNull();
        captured!.LastUpdatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnInventoryDto_WhenRecordExists()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(MakeRecord(1, 250m));

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.InventoryID.Should().Be(1);
        result.QuantityOnHand.Should().Be(250m);
        result.LocationName.Should().Be("Warehouse A");
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenRecordNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((InventoryRecord?)null);

        // Act
        var result = await _service.GetByIdAsync(99);

        // Assert
        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllInventoryRecords()
    {
        // Arrange
        var records = new List<InventoryRecord>
        {
            MakeRecord(1, 100m),
            MakeRecord(2, 200m)
        };
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(records);

        // Act
        var result = (await _service.GetAllAsync()).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(i => i.InventoryID == 1);
        result.Should().Contain(i => i.InventoryID == 2);
    }

    // ─── UpdateAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ShouldReturnUpdatedDto_WhenRecordExists()
    {
        // Arrange
        var existing = MakeRecord(1, 100m);
        var dto = new UpdateInventoryDto
        {
            LocationID = 1,
            ProductID = ProductId,
            LotBatch = "LOT-001-REV",
            QuantityOnHand = 75m,
            QuantityReserved = 10m,
            ReorderPoint = 15m
        };
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<InventoryRecord>()))
                 .ReturnsAsync((InventoryRecord r) => r);

        // Act
        var result = await _service.UpdateAsync(1, dto);

        // Assert
        result.Should().NotBeNull();
        result!.QuantityOnHand.Should().Be(75m);
        result.QuantityReserved.Should().Be(10m);
        result.LotBatch.Should().Be("LOT-001-REV");
    }

    [Fact]
    public async Task UpdateAsync_ShouldRefreshLastUpdatedAt_WhenUpdating()
    {
        // Arrange
        var existing = MakeRecord(1);
        existing.LastUpdatedAt = DateTimeOffset.UtcNow.AddDays(-1); // simulate old timestamp
        var dto = new UpdateInventoryDto { LocationID = 1, ProductID = ProductId, LotBatch = "LOT-001", QuantityOnHand = 50m };

        InventoryRecord? captured = null;
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<InventoryRecord>()))
                 .Callback<InventoryRecord>(r => captured = r)
                 .ReturnsAsync((InventoryRecord r) => r);

        var before = DateTimeOffset.UtcNow;

        // Act
        await _service.UpdateAsync(1, dto);

        var after = DateTimeOffset.UtcNow;

        // Assert
        captured!.LastUpdatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenRecordNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((InventoryRecord?)null);

        // Act
        var result = await _service.UpdateAsync(99, new UpdateInventoryDto { LocationID = 1, ProductID = Guid.NewGuid(), LotBatch = "X" });

        // Assert
        result.Should().BeNull();
    }

    // ─── DeleteAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ShouldReturnTrue_WhenRecordExists()
    {
        // Arrange
        _mockRepo.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(1);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenRecordNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.DeleteAsync(99)).ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(99);

        // Assert
        result.Should().BeFalse();
    }
}
