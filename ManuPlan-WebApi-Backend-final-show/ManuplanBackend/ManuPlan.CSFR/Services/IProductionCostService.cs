using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Models;

namespace ManuPlan.CSFR.Services
{
    public interface IProductionCostService
    {
        Task<IEnumerable<ProductionCost>> GetAllAsync(Guid? woid = null);
        Task<ProductionCost?> GetByIdAsync(Guid id);
        Task<ProductionCost> CreateAsync(ProductionCostCreateDto dto);
        Task<bool> UpdateAsync(Guid id, ProductionCostUpdateDto dto);
        Task<bool> DeleteAsync(Guid id);
        Task<ProductionCost> RecalculateForWorkOrderAsync(Guid woid, RecalculateProductionCostDto dto);
        Task<ProductionCostResponseDto?> GetByIdEnrichedAsync(Guid id);

        // Set sale price + units produced on the latest cost record for a WO
        Task<bool> SetSalePriceAsync(Guid woid, SetSalePriceDto dto);

        // Compute profit per WO from stored cost + sale price.
        // Optional override allows caller to compute what-if scenarios.
        Task<ProfitDto?> GetProfitAsync(Guid woid, decimal? overrideSalePrice = null);

        // Auto-calculate cost using rates × actual quantities from
        // Inventory (consumption) + WorkExecution (qty produced).
        // Eliminates manual amount entry.
        Task<AutoCalculateResultDto> AutoCalculateAsync(Guid woid, AutoCalculateProductionCostDto dto);
    }
}
