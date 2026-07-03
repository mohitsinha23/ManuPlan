using FluentAssertions;
using Moq;
using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Enums;
using ManuPlan.ProductBOM.Models;
using ManuPlan.ProductBOM.Repositories.Interfaces;
using ManuPlan.ProductBOM.Services.Implementation;

namespace ManuPlan.ProductBOM.Tests
{
    public class ProductServiceTests
    {
        private readonly Mock<IProductRepository> _productRepositoryMock;  // ← only this one kept
        private readonly ProductService _productService;

        public ProductServiceTests()
        {
            _productRepositoryMock = new Mock<IProductRepository>();
            _productService = new ProductService(_productRepositoryMock.Object);
        }

        [Fact]
        public async Task AddProductAsync_ValidProduct_ShouldAddSuccessfully()
        {
            // Arrange
            var dto = new CreateProductDto
            {
                SKU = "SW-ZXI-001",
                Title = "Swift ZXI",
                Description = "Maruti Swift",
                UnitOfMeasure = "PCS",
                ProductType = ProductType.Finished
            };

            _productRepositoryMock
                .Setup(r => r.GetBySKUAsync(dto.SKU))
                .ReturnsAsync((Product?)null);

            _productRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<Product>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _productService.AddProductAsync(dto);

            // Assert
            await act.Should().NotThrowAsync();
            _productRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Product>()), Times.Once);
        }

        [Fact]
        public async Task AddProductAsync_DuplicateSKU_ShouldThrowException()
        {
            // Arrange
            var dto = new CreateProductDto
            {
                SKU = "SW-ZXI-001",
                Title = "Swift ZXI",
                Description = "Maruti Swift",
                UnitOfMeasure = "PCS",
                ProductType = ProductType.Finished
            };

            var existingProduct = new Product
            {
                ProductID = Guid.NewGuid(),
                SKU = "SW-ZXI-001"
            };

            _productRepositoryMock
                .Setup(r => r.GetBySKUAsync(dto.SKU))
                .ReturnsAsync(existingProduct);

            // Act
            var act = async () => await _productService.AddProductAsync(dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("SKU already exists!");
        }

        [Fact]
        public async Task GetProductByIdAsync_ValidId_ShouldReturnProduct()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var product = new Product
            {
                ProductID = productId,
                SKU = "SW-ZXI-001",
                Title = "Swift ZXI",
                ProductType = ProductType.Finished,
                Status = ProductStatus.Active
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync(product);

            // Act
            var result = await _productService.GetProductByIdAsync(productId);

            // Assert
            result.Should().NotBeNull();
            result.ProductID.Should().Be(productId);
            result.SKU.Should().Be("SW-ZXI-001");
        }

        [Fact]
        public async Task GetProductByIdAsync_InvalidId_ShouldReturnNull()
        {
            // Arrange
            var productId = Guid.NewGuid();

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync((Product?)null);

            // Act
            var result = await _productService.GetProductByIdAsync(productId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task UpdateProductAsync_ValidId_ShouldUpdateSuccessfully()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var dto = new CreateProductDto
            {
                SKU = "SW-ZXI-002",
                Title = "Swift ZXI Updated",
                Description = "Updated",
                UnitOfMeasure = "PCS",
                ProductType = ProductType.Finished
            };

            var existingProduct = new Product
            {
                ProductID = productId,
                SKU = "SW-ZXI-001",
                Title = "Swift ZXI",
                Status = ProductStatus.Active
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync(existingProduct);

            _productRepositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<Product>()))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _productService.UpdateProductAsync(productId, dto);

            // Assert
            await act.Should().NotThrowAsync();
            _productRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Once);
        }

        [Fact]
        public async Task UpdateProductAsync_InvalidId_ShouldThrowException()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var dto = new CreateProductDto
            {
                SKU = "SW-ZXI-001",
                Title = "Swift ZXI",
                Description = "Test",
                UnitOfMeasure = "PCS",
                ProductType = ProductType.Finished
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync((Product?)null);

            // Act
            var act = async () => await _productService.UpdateProductAsync(productId, dto);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Product not found!");
        }

        [Fact]
        public async Task DeleteProductAsync_ValidId_ShouldDeleteSuccessfully()
        {
            // Arrange
            var productId = Guid.NewGuid();
            var existingProduct = new Product
            {
                ProductID = productId,
                SKU = "SW-ZXI-001",
                Status = ProductStatus.Active
            };

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync(existingProduct);

            _productRepositoryMock
                .Setup(r => r.DeleteAsync(productId))
                .Returns(Task.CompletedTask);

            // Act
            var act = async () => await _productService.DeleteProductAsync(productId);

            // Assert
            await act.Should().NotThrowAsync();
            _productRepositoryMock.Verify(r => r.DeleteAsync(productId), Times.Once);
        }

        [Fact]
        public async Task DeleteProductAsync_InvalidId_ShouldThrowException()
        {
            // Arrange
            var productId = Guid.NewGuid();

            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(productId))
                .ReturnsAsync((Product?)null);

            // Act
            var act = async () => await _productService.DeleteProductAsync(productId);

            // Assert
            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Product not found!");
        }

        [Fact]
        public async Task GetAllProductsAsync_ShouldReturnAllProducts()
        {
            // Arrange
            var products = new List<Product>
            {
                new Product { ProductID = Guid.NewGuid(), SKU = "SW-ZXI-001", Title = "Swift ZXI", ProductType = ProductType.Finished, Status = ProductStatus.Active },
                new Product { ProductID = Guid.NewGuid(), SKU = "ENG-1200", Title = "Engine 1.2L", ProductType = ProductType.Component, Status = ProductStatus.Active }
            };

            _productRepositoryMock
                .Setup(r => r.GetAllAsync())
                .ReturnsAsync(products);

            // Act
            var result = await _productService.GetAllProductsAsync();

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(2);
        }
    }
}