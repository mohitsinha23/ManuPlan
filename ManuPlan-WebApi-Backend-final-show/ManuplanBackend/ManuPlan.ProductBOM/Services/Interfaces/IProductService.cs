using ManuPlan.ProductBOM.DTOs;

namespace ManuPlan.ProductBOM.Services.Interfaces
{
    public interface IProductService
    {
        Task<IEnumerable<ProductResponseDto>> GetAllProductsAsync();
        Task<IEnumerable<ProductDropdownDto>> GetRawMaterialsAsync();
        Task<ProductResponseDto?> GetProductByIdAsync(Guid id);
        Task AddProductAsync(CreateProductDto dto);
        Task UpdateProductAsync(Guid id, CreateProductDto dto);
        Task UpdateProductStatusAsync(Guid id, UpdateProductStatusDto dto);
        Task DeleteProductAsync(Guid id);
    }
}
