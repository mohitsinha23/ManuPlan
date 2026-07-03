using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Enums;
using ManuPlan.ProductBOM.Models;
using ManuPlan.ProductBOM.Repositories.Interfaces;
using ManuPlan.ProductBOM.Services.Clients;
using ManuPlan.ProductBOM.Services.Interfaces;
using ManuPlan.ProductBOM.Helpers;

namespace ManuPlan.ProductBOM.Services.Implementation
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository    _productRepository;
        private readonly IAuditService         _audit;
        private readonly ILogger<ProductService> _logger;

        public ProductService(
            IProductRepository     productRepository,
            IAuditService          audit,
            ILogger<ProductService> logger)
        {
            _productRepository = productRepository;
            _audit             = audit;
            _logger            = logger;
        }

        public async Task<IEnumerable<ProductResponseDto>> GetAllProductsAsync()
        {
            var products = await _productRepository.GetAllAsync();
            return products.Select(p => new ProductResponseDto
            {
                ProductID = p.ProductID,
                SKU = p.SKU,
                Title = p.Title,
                Description = p.Description,
                UnitOfMeasure = p.UnitOfMeasure,
                ProductType = p.ProductType,
                Status = p.Status,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            });
        }

        public async Task<IEnumerable<ProductDropdownDto>> GetRawMaterialsAsync()
        {
            var products = await _productRepository.GetAllAsync();
            return products
                .Where(p => p.ProductType == ProductType.Raw && p.Status == ProductStatus.Active)
                .Select(p => new ProductDropdownDto
                {
                    ProductID = p.ProductID,
                    Title = p.Title,
                    SKU = p.SKU,
                    Supplier = null,
                    ProductType = p.ProductType.ToString()
                })
                .OrderBy(p => p.Title)
                .ToList();
        }

        public async Task<ProductResponseDto?> GetProductByIdAsync(Guid id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null) return null;
            return new ProductResponseDto
            {
                ProductID = product.ProductID,
                SKU = product.SKU,
                Title = product.Title,
                Description = product.Description,
                UnitOfMeasure = product.UnitOfMeasure,
                ProductType = product.ProductType,
                Status = product.Status,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt
            };
        }

        public async Task AddProductAsync(CreateProductDto dto)
        {
            // SKU duplicate check
            var existing = await _productRepository.GetBySKUAsync(dto.SKU);
            if (existing != null)
                throw new ConflictException(ErrorMessages.SkuExists);

            var product = new Product
            {
                ProductID = Guid.NewGuid(),
                SKU = dto.SKU,
                Title = dto.Title,
                Description = dto.Description,
                UnitOfMeasure = dto.UnitOfMeasure,
                ProductType = dto.ProductType,
                Status = ProductStatus.Active,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _productRepository.AddAsync(product);

            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.Product,
                product.ProductID.ToString(),
                new
                { 
                    product.SKU,
                    product.Title,
                    product.ProductType,
                    status = product.Status.ToString() 
                });
        }

        public async Task UpdateProductAsync(Guid id, CreateProductDto dto)
        {
            var existing = await _productRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.ProductNotFound);

            existing.SKU = dto.SKU;
            existing.Title = dto.Title;
            existing.Description = dto.Description;
            existing.UnitOfMeasure = dto.UnitOfMeasure;
            existing.ProductType = dto.ProductType;
            existing.UpdatedAt = DateTime.UtcNow;

            await _productRepository.UpdateAsync(existing);

            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.Product,
                id.ToString(),
                new { existing.SKU,
                    existing.Title,
                    existing.ProductType 
                });
        }
        public async Task UpdateProductStatusAsync(Guid id, UpdateProductStatusDto dto)
        {
            var existing = await _productRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.ProductNotFound);

            var oldStatus = existing.Status;

            existing.Status = dto.Status;
            existing.UpdatedAt = DateTime.UtcNow;

            await _productRepository.UpdateAsync(existing);

            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.Product,
                id.ToString(),
                new { oldStatus = oldStatus.ToString(),
                    newStatus = dto.Status.ToString()
                });
        }

        public async Task DeleteProductAsync(Guid id)
        {
            var existing = await _productRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.ProductNotFound);

            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.Product,
                id.ToString(),
                new { existing.SKU, existing.Title });

            await _productRepository.DeleteAsync(id);
        }
    }
}