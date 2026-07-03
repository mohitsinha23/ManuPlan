using FluentAssertions;
using Moq;
using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Enums;
using ManuPlan.ProductBOM.Models;
using ManuPlan.ProductBOM.Repositories.Interfaces;
using ManuPlan.ProductBOM.Services.Implementation;

namespace ManuPlan.ProductBOM.Tests
{
    public class BOMServiceTests
    {
        private readonly Mock<IBOMRepository> _bomRepositoryMock;
        private readonly Mock<IProductRepository> _productRepositoryMock;
        private readonly BOMService _bomService;

        public BOMServiceTests()
        {
            _bomRepositoryMock = new Mock<IBOMRepository>();
            _productRepositoryMock = new Mock<IProductRepository>();
            _bomService = new BOMService(
                _bomRepositoryMock.Object,
                _productRepositoryMock.Object
            );
        }

        // ─── ADD ───────────────────────────────────────────────────

        [Fact]
        public async Task AddBOMAsync_ValidBOM_ShouldAddSuccessfully()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var componentId = Guid.NewGuid();

            var dto = new CreateBOMDto
            {
                ProductID = productId,
                Version = "v1.0",
                EffectiveFrom = DateTime.UtcNow,
                Lines = new List<BOMLine>
                {
                    new BOMLine { ComponentID = componentId, QtyPer = 2.5m, ScrapFactor = 0.05m }
                }
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync(new Product { ProductID = productId });

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(componentId))
                .ReturnsAsync(new Product { ProductID = componentId });

            _bomRepositoryMock
                .Setup(r => r.GetByProductIdAsync(productId))
                .ReturnsAsync(new List<BOM>());

            _bomRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<BOM>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _bomService.AddBOMAsync(dto);

            // Assert
            await act.Should().NotThrowAsync();
            _bomRepositoryMock.Verify(r => r.AddAsync(It.IsAny<BOM>()), Times.Once);
        }

        [Fact]
        public async Task AddBOMAsync_ProductNotFound_ShouldThrowException()
        {
            // Arrange
            var dto = new CreateBOMDto
            {
                ProductID = Guid.NewGuid(),
                Version = "v1.0",
                EffectiveFrom = DateTime.UtcNow,
                Lines = new List<BOMLine>()
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(dto.ProductID))
                .ReturnsAsync((Product?)null);

            // Act
            var act = async () => await _bomService.AddBOMAsync(dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Product not found!");
        }

        [Fact]
        public async Task AddBOMAsync_DuplicateVersion_ShouldThrowException()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var dto = new CreateBOMDto
            {
                ProductID = productId,
                Version = "v1.0",
                EffectiveFrom = DateTime.UtcNow,
                Lines = new List<BOMLine>()
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync(new Product { ProductID = productId });

            _bomRepositoryMock
                .Setup(r => r.GetByProductIdAsync(productId))
                .ReturnsAsync(new List<BOM>
                {
                    new BOM { Version = "v1.0" }
                });

            // Act
            var act = async () => await _bomService.AddBOMAsync(dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("BOM version already exists for this product!");
        }

        [Fact]
        public async Task AddBOMAsync_InvalidComponentID_ShouldThrowException()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var fakeComponentId = Guid.NewGuid();

            var dto = new CreateBOMDto
            {
                ProductID = productId,
                Version = "v1.0",
                EffectiveFrom = DateTime.UtcNow,
                Lines = new List<BOMLine>
                {
                    new BOMLine { ComponentID = fakeComponentId, QtyPer = 1.0m, ScrapFactor = 0m }
                }
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync(new Product { ProductID = productId });

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(fakeComponentId))
                .ReturnsAsync((Product?)null); // component not found

            _bomRepositoryMock
                .Setup(r => r.GetByProductIdAsync(productId))
                .ReturnsAsync(new List<BOM>());

            // Act
            var act = async () => await _bomService.AddBOMAsync(dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage($"*{fakeComponentId}*");
        }

        // ─── GET ───────────────────────────────────────────────────

        [Fact]
        public async Task GetAllBOMsAsync_ShouldReturnAllBOMs()
        {
            // Arrange
            var product = new Product { ProductID = Guid.NewGuid(), SKU = "FG-001", Title = "Valve" };
            var boms = new List<BOM>
            {
                new BOM
                {
                    BOMID = Guid.NewGuid(),
                    ProductID = product.ProductID,
                    Product = product,
                    Version = "v1.0",
                    LinesJSON = "[]",
                    EffectiveFrom = DateTime.UtcNow,
                    Status = BOMStatus.Active
                }
            };

            _bomRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(boms);

            // Act
            var result = await _bomService.GetAllBOMsAsync();

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(1);
        }

        [Fact]
        public async Task GetBOMByIdAsync_ValidId_ShouldReturnBOM()
        {
            // Arrange
            var bomId = Guid.NewGuid();
            var product = new Product { ProductID = Guid.NewGuid(), SKU = "FG-001", Title = "Valve" };
            var bom = new BOM
            {
                BOMID = bomId,
                ProductID = product.ProductID,
                Product = product,
                Version = "v1.0",
                LinesJSON = "[]",
                EffectiveFrom = DateTime.UtcNow,
                Status = BOMStatus.Active
            };

            _bomRepositoryMock
                .Setup(r => r.GetByIdAsync(bomId))
                .ReturnsAsync(bom);

            // Act
            var result = await _bomService.GetBOMByIdAsync(bomId);

            // Assert
            result.Should().NotBeNull();
            result!.BOMID.Should().Be(bomId);
            result.Version.Should().Be("v1.0");
        }

        [Fact]
        public async Task GetBOMByIdAsync_InvalidId_ShouldReturnNull()
        {
            // Arrange
            var bomId = Guid.NewGuid();

            _bomRepositoryMock
                .Setup(r => r.GetByIdAsync(bomId))
                .ReturnsAsync((BOM?)null);

            // Act
            var result = await _bomService.GetBOMByIdAsync(bomId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetBOMsByProductIdAsync_ShouldReturnBOMs()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var product = new Product { ProductID = productId, SKU = "FG-001", Title = "Valve" };
            var boms = new List<BOM>
            {
                new BOM { BOMID = Guid.NewGuid(), ProductID = productId, Product = product, Version = "v1.0", LinesJSON = "[]", Status = BOMStatus.Active },
                new BOM { BOMID = Guid.NewGuid(), ProductID = productId, Product = product, Version = "v2.0", LinesJSON = "[]", Status = BOMStatus.Inactive }
            };

            _bomRepositoryMock
                .Setup(r => r.GetByProductIdAsync(productId))
                .ReturnsAsync(boms);

            // Act
            var result = await _bomService.GetBOMsByProductIdAsync(productId);

            // Assert
            result.Should().HaveCount(2);
        }

        // ─── UPDATE ────────────────────────────────────────────────

        [Fact]
        public async Task UpdateBOMAsync_ValidId_ShouldUpdateSuccessfully()
        {
            // Arrange
            var bomId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var dto = new CreateBOMDto
            {
                ProductID = productId,
                Version = "v2.0",
                EffectiveFrom = DateTime.UtcNow,
                Lines = new List<BOMLine>()
            };

            var existingBOM = new BOM
            {
                BOMID = bomId,
                ProductID = productId,
                Version = "v1.0",
                LinesJSON = "[]",
                Status = BOMStatus.Active
            };

            _bomRepositoryMock
                .Setup(r => r.GetByIdAsync(bomId))
                .ReturnsAsync(existingBOM);

            _bomRepositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<BOM>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _bomService.UpdateBOMAsync(bomId, dto);

            // Assert
            await act.Should().NotThrowAsync();
            _bomRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<BOM>()), Times.Once);
        }

        [Fact]
        public async Task UpdateBOMAsync_InvalidId_ShouldThrowException()
        {
            // Arrange
            var bomId = Guid.NewGuid();
            var dto = new CreateBOMDto
            {
                ProductID = Guid.NewGuid(),
                Version = "v2.0",
                EffectiveFrom = DateTime.UtcNow,
                Lines = new List<BOMLine>()
            };

            _bomRepositoryMock
                .Setup(r => r.GetByIdAsync(bomId))
                .ReturnsAsync((BOM?)null);

            // Act
            var act = async () => await _bomService.UpdateBOMAsync(bomId, dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("BOM not found!");
        }

        // ─── DELETE ────────────────────────────────────────────────

        [Fact]
        public async Task DeleteBOMAsync_ValidId_ShouldDeleteSuccessfully()
        {
            // Arrange
            var bomId = Guid.NewGuid();

            _bomRepositoryMock
                .Setup(r => r.GetByIdAsync(bomId))
                .ReturnsAsync(new BOM { BOMID = bomId });

            _bomRepositoryMock
                .Setup(r => r.DeleteAsync(bomId))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _bomService.DeleteBOMAsync(bomId);

            // Assert
            await act.Should().NotThrowAsync();
            _bomRepositoryMock.Verify(r => r.DeleteAsync(bomId), Times.Once);
        }

        [Fact]
        public async Task DeleteBOMAsync_InvalidId_ShouldThrowException()
        {
            // Arrange
            var bomId = Guid.NewGuid();

            _bomRepositoryMock
                .Setup(r => r.GetByIdAsync(bomId))
                .ReturnsAsync((BOM?)null);

            // Act
            var act = async () => await _bomService.DeleteBOMAsync(bomId);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("BOM not found!");
        }
    }
}