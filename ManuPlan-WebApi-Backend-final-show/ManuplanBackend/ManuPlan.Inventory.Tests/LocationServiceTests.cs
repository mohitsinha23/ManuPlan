using FluentAssertions;
using Moq;
using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Enums;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services;

namespace ManuPlan.Inventory.Tests;

public class LocationServiceTests
{
    private readonly Mock<ILocationRepository> _mockRepo;
    private readonly LocationService _service;

    public LocationServiceTests()
    {
        _mockRepo = new Mock<ILocationRepository>();
        _service = new LocationService(_mockRepo.Object);
    }

    // ─── CreateAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ShouldReturnLocationDto_WhenValidDto()
    {
        // Arrange
        var dto = new CreateLocationDto
        {
            Name = "Warehouse A",
            Type = LocationType.Warehouse,
            AddressJSON = "{\"city\":\"Mumbai\"}",
            Status = LocationStatus.Active
        };
        var returnedEntity = new Location
        {
            LocationID = 1,
            Name = dto.Name,
            Type = dto.Type,
            AddressJSON = dto.AddressJSON,
            Status = dto.Status
        };
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<Location>()))
                 .ReturnsAsync(returnedEntity);

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.LocationID.Should().Be(1);
        result.Name.Should().Be("Warehouse A");
        result.Type.Should().Be(LocationType.Warehouse);
        result.Status.Should().Be(LocationStatus.Active);
        result.AddressJSON.Should().Be("{\"city\":\"Mumbai\"}");
    }

    [Fact]
    public async Task CreateAsync_ShouldCallRepositoryCreateOnce_WhenValidDto()
    {
        // Arrange
        var dto = new CreateLocationDto { Name = "Store X", Type = LocationType.Store, Status = LocationStatus.Active };
        _mockRepo.Setup(r => r.CreateAsync(It.IsAny<Location>()))
                 .ReturnsAsync(new Location { LocationID = 2, Name = "Store X", Type = LocationType.Store, Status = LocationStatus.Active });

        // Act
        await _service.CreateAsync(dto);

        // Assert
        _mockRepo.Verify(r => r.CreateAsync(It.IsAny<Location>()), Times.Once);
    }

    // ─── GetByIdAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ShouldReturnLocationDto_WhenLocationExists()
    {
        // Arrange
        var entity = new Location
        {
            LocationID = 1,
            Name = "Store B",
            Type = LocationType.Store,
            Status = LocationStatus.Active
        };
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(entity);

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.LocationID.Should().Be(1);
        result.Name.Should().Be("Store B");
        result.Type.Should().Be(LocationType.Store);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenLocationNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Location?)null);

        // Act
        var result = await _service.GetByIdAsync(99);

        // Assert
        result.Should().BeNull();
    }

    // ─── GetAllAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllLocations_WhenLocationsExist()
    {
        // Arrange
        var entities = new List<Location>
        {
            new() { LocationID = 1, Name = "Warehouse A", Type = LocationType.Warehouse, Status = LocationStatus.Active },
            new() { LocationID = 2, Name = "Store B",     Type = LocationType.Store,     Status = LocationStatus.Active },
            new() { LocationID = 3, Name = "WC-01",       Type = LocationType.WorkCenter, Status = LocationStatus.Inactive }
        };
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(entities);

        // Act
        var result = (await _service.GetAllAsync()).ToList();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(l => l.Name == "Warehouse A");
        result.Should().Contain(l => l.Name == "Store B");
        result.Should().Contain(l => l.Name == "WC-01");
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnEmptyCollection_WhenNoLocationsExist()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Location>());

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().BeEmpty();
    }

    // ─── UpdateAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ShouldReturnUpdatedDto_WhenLocationExists()
    {
        // Arrange
        var existing = new Location
        {
            LocationID = 1,
            Name = "Old Name",
            Type = LocationType.Warehouse,
            Status = LocationStatus.Active
        };
        var dto = new UpdateLocationDto
        {
            Name = "New Name",
            Type = LocationType.Store,
            AddressJSON = null,
            Status = LocationStatus.Inactive
        };
        _mockRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<Location>()))
                 .ReturnsAsync((Location l) => l);

        // Act
        var result = await _service.UpdateAsync(1, dto);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("New Name");
        result.Type.Should().Be(LocationType.Store);
        result.Status.Should().Be(LocationStatus.Inactive);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNull_WhenLocationNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Location?)null);

        // Act
        var result = await _service.UpdateAsync(99, new UpdateLocationDto { Name = "X", Type = LocationType.Warehouse, Status = LocationStatus.Active });

        // Assert
        result.Should().BeNull();
    }

    // ─── DeleteAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ShouldReturnTrue_WhenLocationExists()
    {
        // Arrange
        _mockRepo.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(1);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenLocationNotFound()
    {
        // Arrange
        _mockRepo.Setup(r => r.DeleteAsync(99)).ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(99);

        // Assert
        result.Should().BeFalse();
    }
}
