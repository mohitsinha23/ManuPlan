using FluentAssertions;
using Moq;
using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Enums;
using ManuPlan.ProductBOM.Models;
using ManuPlan.ProductBOM.Repositories.Interfaces;
using ManuPlan.ProductBOM.Services.Implementations;

namespace ManuPlan.ProductBOM.Tests
{
    public class RoutingServiceTests
    {
        private readonly Mock<IRoutingRepository> _routingRepositoryMock;
        private readonly Mock<IProductRepository> _productRepositoryMock;
        private readonly RoutingService _routingService;

        public RoutingServiceTests()
        {
            _routingRepositoryMock = new Mock<IRoutingRepository>();
            _productRepositoryMock = new Mock<IProductRepository>();
            _routingService = new RoutingService(
                _routingRepositoryMock.Object,
                _productRepositoryMock.Object
            );
        }

        // ─── ADD ───────────────────────────────────────────────────

        [Fact]
        public async Task AddRoutingAsync_ValidRouting_ShouldAddSuccessfully()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var dto = new CreateRoutingDto
            {
                ProductID = productId,
                Version = "v1.0",
                Operations = new List<RoutingOperation>
                {
                    new RoutingOperation
                    {
                        OpSeq = 10,
                        WorkCenterID = Guid.NewGuid(),
                        StdTime = 30.0m,
                        SetupTime = 15.0m
                    }
                }
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync(new Product { ProductID = productId });

            _routingRepositoryMock
                .Setup(r => r.GetByProductIdAsync(productId))
                .ReturnsAsync(new List<Routing>());

            _routingRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<Routing>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _routingService.AddRoutingAsync(dto);

            // Assert
            await act.Should().NotThrowAsync();
            _routingRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Routing>()), Times.Once);
        }

        [Fact]
        public async Task AddRoutingAsync_ProductNotFound_ShouldThrowException()
        {
            // Arrange
            var dto = new CreateRoutingDto
            {
                ProductID = Guid.NewGuid(),
                Version = "v1.0",
                Operations = new List<RoutingOperation>()
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(dto.ProductID))
                .ReturnsAsync((Product?)null);

            // Act
            var act = async () => await _routingService.AddRoutingAsync(dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Product not found!");
        }

        [Fact]
        public async Task AddRoutingAsync_DuplicateVersion_ShouldThrowException()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var dto = new CreateRoutingDto
            {
                ProductID = productId,
                Version = "v1.0",
                Operations = new List<RoutingOperation>()
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync(new Product { ProductID = productId });

            _routingRepositoryMock
                .Setup(r => r.GetByProductIdAsync(productId))
                .ReturnsAsync(new List<Routing>
                {
                    new Routing { Version = "v1.0" }
                });

            // Act
            var act = async () => await _routingService.AddRoutingAsync(dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Routing version already exists for this product!");
        }

        // ─── GET ───────────────────────────────────────────────────

        [Fact]
        public async Task GetAllRoutingsAsync_ShouldReturnAllRoutings()
        {
            // Arrange
            var product = new Product { ProductID = Guid.NewGuid(), SKU = "FG-001", Title = "Valve" };
            var routings = new List<Routing>
            {
                new Routing
                {
                    RoutingID = Guid.NewGuid(),
                    ProductID = product.ProductID,
                    Product = product,
                    Version = "v1.0",
                    OperationsJSON = "[]",
                    Status = RoutingStatus.Active
                }
            };

            _routingRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(routings);

            // Act
            var result = await _routingService.GetAllRoutingsAsync();

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(1);
        }

        [Fact]
        public async Task GetRoutingByIdAsync_ValidId_ShouldReturnRouting()
        {
            // Arrange
            var routingId = Guid.NewGuid();
            var product = new Product { ProductID = Guid.NewGuid(), SKU = "FG-001", Title = "Valve" };
            var routing = new Routing
            {
                RoutingID = routingId,
                ProductID = product.ProductID,
                Product = product,
                Version = "v1.0",
                OperationsJSON = "[]",
                Status = RoutingStatus.Active
            };

            _routingRepositoryMock
                .Setup(r => r.GetByIdAsync(routingId))
                .ReturnsAsync(routing);

            // Act
            var result = await _routingService.GetRoutingByIdAsync(routingId);

            // Assert
            result.Should().NotBeNull();
            result!.RoutingID.Should().Be(routingId);
            result.Version.Should().Be("v1.0");
        }

        [Fact]
        public async Task GetRoutingByIdAsync_InvalidId_ShouldReturnNull()
        {
            // Arrange
            var routingId = Guid.NewGuid();

            _routingRepositoryMock
                .Setup(r => r.GetByIdAsync(routingId))
                .ReturnsAsync((Routing?)null);

            // Act
            var result = await _routingService.GetRoutingByIdAsync(routingId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetRoutingsByProductIdAsync_ShouldReturnRoutings()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var product = new Product { ProductID = productId, SKU = "FG-001", Title = "Valve" };
            var routings = new List<Routing>
            {
                new Routing { RoutingID = Guid.NewGuid(), ProductID = productId, Product = product, Version = "v1.0", OperationsJSON = "[]", Status = RoutingStatus.Active },
                new Routing { RoutingID = Guid.NewGuid(), ProductID = productId, Product = product, Version = "v2.0", OperationsJSON = "[]", Status = RoutingStatus.Inactive }
            };

            _routingRepositoryMock
                .Setup(r => r.GetByProductIdAsync(productId))
                .ReturnsAsync(routings);

            // Act
            var result = await _routingService.GetRoutingsByProductIdAsync(productId);

            // Assert
            result.Should().HaveCount(2);
        }

        // ─── UPDATE ────────────────────────────────────────────────

        [Fact]
        public async Task UpdateRoutingAsync_ValidId_ShouldUpdateSuccessfully()
        {
            // Arrange
            var routingId = Guid.NewGuid();
            var dto = new CreateRoutingDto
            {
                ProductID = Guid.NewGuid(),
                Version = "v2.0",
                Operations = new List<RoutingOperation>()
            };

            var existingRouting = new Routing
            {
                RoutingID = routingId,
                Version = "v1.0",
                OperationsJSON = "[]",
                Status = RoutingStatus.Active
            };

            _routingRepositoryMock
                .Setup(r => r.GetByIdAsync(routingId))
                .ReturnsAsync(existingRouting);

            _routingRepositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<Routing>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _routingService.UpdateRoutingAsync(routingId, dto);

            // Assert
            await act.Should().NotThrowAsync();
            _routingRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Routing>()), Times.Once);
        }

        [Fact]
        public async Task UpdateRoutingAsync_InvalidId_ShouldThrowException()
        {
            // Arrange
            var routingId = Guid.NewGuid();
            var dto = new CreateRoutingDto
            {
                ProductID = Guid.NewGuid(),
                Version = "v2.0",
                Operations = new List<RoutingOperation>()
            };

            _routingRepositoryMock
                .Setup(r => r.GetByIdAsync(routingId))
                .ReturnsAsync((Routing?)null);

            // Act
            var act = async () => await _routingService.UpdateRoutingAsync(routingId, dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Routing not found!");
        }

        // ─── DELETE ────────────────────────────────────────────────

        [Fact]
        public async Task DeleteRoutingAsync_ValidId_ShouldDeleteSuccessfully()
        {
            // Arrange
            var routingId = Guid.NewGuid();

            _routingRepositoryMock
                .Setup(r => r.GetByIdAsync(routingId))
                .ReturnsAsync(new Routing { RoutingID = routingId });

            _routingRepositoryMock
                .Setup(r => r.DeleteAsync(routingId))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _routingService.DeleteRoutingAsync(routingId);

            // Assert
            await act.Should().NotThrowAsync();
            _routingRepositoryMock.Verify(r => r.DeleteAsync(routingId), Times.Once);
        }

        [Fact]
        public async Task DeleteRoutingAsync_InvalidId_ShouldThrowException()
        {
            // Arrange
            var routingId = Guid.NewGuid();

            _routingRepositoryMock
                .Setup(r => r.GetByIdAsync(routingId))
                .ReturnsAsync((Routing?)null);

            // Act
            var act = async () => await _routingService.DeleteRoutingAsync(routingId);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Routing not found!");
        }
    }
}