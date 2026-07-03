using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services.Clients;

namespace ManuPlan.CSFR.Services
{
    public class ProductionCostService : IProductionCostService
    {
        private readonly IProductionCostRepository _repository;
        private readonly IScrapRecordRepository _scrapRepository;
        private readonly IWorkOrderClient _workOrderClient;
        private readonly IInventoryClient _inventoryClient;
        private readonly IAuditService _audit;

        public ProductionCostService(
            IProductionCostRepository repository,
            IScrapRecordRepository scrapRepository,
            IWorkOrderClient workOrderClient,
            IInventoryClient inventoryClient,
            IAuditService audit)
        {
            _repository = repository;
            _scrapRepository = scrapRepository;
            _workOrderClient = workOrderClient;
            _inventoryClient = inventoryClient;
            _audit = audit;
        }

        public Task<IEnumerable<ProductionCost>> GetAllAsync(Guid? woid = null)
            => _repository.GetAllAsync(woid);

        public Task<ProductionCost?> GetByIdAsync(Guid id)
            => _repository.GetByIdAsync(id);

        public async Task<ProductionCost> CreateAsync(ProductionCostCreateDto dto)
        {
            EnsureNonNegative(dto.MaterialCost, dto.LaborCost, dto.OverheadCost, dto.ScrapCost);

            var woExists = await _workOrderClient.ExistsAsync(dto.WOID);
            if (!woExists)
                throw new ArgumentException($"WorkOrder '{dto.WOID}' does not exist.", nameof(dto.WOID));

            var entity = new ProductionCost
            {
                CostID = Guid.NewGuid(),
                WOID = dto.WOID,
                MaterialCost = dto.MaterialCost,
                LaborCost = dto.LaborCost,
                OverheadCost = dto.OverheadCost,
                ScrapCost = dto.ScrapCost,
                TotalCost = dto.MaterialCost + dto.LaborCost + dto.OverheadCost + dto.ScrapCost,
                CalculatedAt = DateTime.UtcNow
            };
            await _repository.AddAsync(entity);
            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.ProductionCost,
                entity.CostID.ToString(),
                new { entity.WOID, entity.TotalCost, entity.MaterialCost, entity.LaborCost, entity.OverheadCost });
            return entity;
        }

        public async Task<bool> UpdateAsync(Guid id, ProductionCostUpdateDto dto)
        {
            EnsureNonNegative(dto.MaterialCost, dto.LaborCost, dto.OverheadCost, dto.ScrapCost);

            var entity = await _repository.GetByIdAsync(id);
            if (entity is null) return false;

            entity.MaterialCost = dto.MaterialCost;
            entity.LaborCost = dto.LaborCost;
            entity.OverheadCost = dto.OverheadCost;
            entity.ScrapCost = dto.ScrapCost;
            entity.TotalCost = dto.MaterialCost + dto.LaborCost + dto.OverheadCost + dto.ScrapCost;
            entity.CalculatedAt = DateTime.UtcNow;

            await _repository.UpdateAsync(entity);
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.ProductionCost,
                id.ToString(),
                new { entity.WOID, entity.TotalCost });
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.ProductionCost,
                id.ToString(),
                new { id });
            return await _repository.DeleteAsync(id);
        }

        public async Task<ProductionCost> RecalculateForWorkOrderAsync(Guid woid, RecalculateProductionCostDto dto)
        {
            EnsureNonNegative(dto.MaterialCost, dto.LaborCost, dto.OverheadCost, 0m);

            if (!await _workOrderClient.ExistsAsync(woid))
                throw new ArgumentException($"WorkOrder '{woid}' does not exist.", nameof(woid));

            var scrapCost = await _scrapRepository.GetTotalScrapCostAsync(woid);

            var entity = new ProductionCost
            {
                CostID = Guid.NewGuid(),
                WOID = woid,
                MaterialCost = dto.MaterialCost,
                LaborCost = dto.LaborCost,
                OverheadCost = dto.OverheadCost,
                ScrapCost = scrapCost,
                TotalCost = dto.MaterialCost + dto.LaborCost + dto.OverheadCost + scrapCost,
                CalculatedAt = DateTime.UtcNow
            };
            await _repository.AddAsync(entity);
            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.ProductionCost,
                entity.CostID.ToString(),
                new { entity.WOID, entity.TotalCost, source = "Recalculate" });
            return entity;
        }

        private static void EnsureNonNegative(decimal material, decimal labor, decimal overhead, decimal scrap)
        {
            if (material < 0m || labor < 0m || overhead < 0m || scrap < 0m)
                throw new ArgumentException("Cost components cannot be negative.");
        }
        public async Task<ProductionCostResponseDto?> GetByIdEnrichedAsync(Guid id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity is null) return null;

            var wo = await _workOrderClient.GetByIdAsync(entity.WOID);

            return new ProductionCostResponseDto
            {
                CostID = entity.CostID,
                WOID = entity.WOID,
                WorkOrderDetails = wo is null ? "Unknown" : $"WO:{entity.WOID} | Status:{wo.Status}",
                MaterialCost = entity.MaterialCost,
                LaborCost = entity.LaborCost,
                OverheadCost = entity.OverheadCost,
                ScrapCost = entity.ScrapCost,
                TotalCost = entity.TotalCost,
                SalePrice = entity.SalePrice,
                UnitsProduced = entity.UnitsProduced,
                CalculatedAt = entity.CalculatedAt
            };
        }

        // ============================================================
        // Set Sale Price + Units on the latest cost record for a WO.
        // Called by Finance after WO completion + dispatch.
        // ============================================================
        public async Task<bool> SetSalePriceAsync(Guid woid, SetSalePriceDto dto)
        {
            if (dto.SalePrice < 0m)
                throw new ArgumentException("Sale price cannot be negative.");
            if (dto.UnitsProduced <= 0m)
                throw new ArgumentException("Units produced must be greater than zero.");

            var costs = await _repository.GetAllAsync(woid);
            var latest = costs.OrderByDescending(c => c.CalculatedAt).FirstOrDefault();
            if (latest is null) return false;

            latest.SalePrice = dto.SalePrice;
            latest.UnitsProduced = dto.UnitsProduced;
            await _repository.UpdateAsync(latest);

            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.ProductionCost,
                latest.CostID.ToString(),
                new { latest.WOID, action = "SetSalePrice", salePrice = dto.SalePrice, units = dto.UnitsProduced });

            return true;
        }

        // ============================================================
        // Auto-Calculate Production Cost
        // ------------------------------------------------------------
        // Pulls actual data from Inventory + WorkExecution and applies
        // rates supplied by caller. Replaces manual amount entry.
        //
        // Material  = consumed_qty (Inventory)   × MaterialUnitCost
        // Labor     = qty_produced (WE)          × LaborCostPerUnit
        // Overhead  = qty_produced (WE)          × OverheadCostPerUnit
        // Scrap     = aggregated from ScrapRecord (existing)
        // Total     = sum
        // ============================================================
        public async Task<AutoCalculateResultDto> AutoCalculateAsync(
            Guid woid, AutoCalculateProductionCostDto dto)
        {
            EnsureNonNegative(dto.MaterialUnitCost, dto.LaborCostPerUnit, dto.OverheadCostPerUnit, 0m);

            // 1. Verify WO exists
            var wo = await _workOrderClient.GetByIdAsync(woid);
            if (wo is null)
                throw new ArgumentException($"WorkOrder '{woid}' does not exist.", nameof(woid));

            // 2. Determine qty produced (prefer completed; fall back to planned)
            var qtyProduced = wo.CompletedQty ?? wo.PlannedQty ?? 0m;
            if (qtyProduced <= 0m)
                throw new ArgumentException(
                    $"WorkOrder '{woid}' has no produced quantity. " +
                    "Auto-calculation requires the WO to have completed or planned qty.");

            // 3. Pull total consumed material from Inventory (WOIssue movements)
            var consumedQty = await _inventoryClient.GetTotalConsumedQtyForWoAsync(woid);

            // 4. Pull scrap aggregation from existing scrap repo
            var scrapCost = await _scrapRepository.GetTotalScrapCostAsync(woid);

            // 5. Apply rates
            var materialCost = consumedQty * dto.MaterialUnitCost;
            var laborCost = qtyProduced * dto.LaborCostPerUnit;
            var overheadCost = qtyProduced * dto.OverheadCostPerUnit;
            var totalCost = materialCost + laborCost + overheadCost + scrapCost;

            // 6. Persist as new ProductionCost record
            var entity = new ProductionCost
            {
                CostID = Guid.NewGuid(),
                WOID = woid,
                MaterialCost = materialCost,
                LaborCost = laborCost,
                OverheadCost = overheadCost,
                ScrapCost = scrapCost,
                TotalCost = totalCost,
                UnitsProduced = qtyProduced,
                CalculatedAt = DateTime.UtcNow
            };
            await _repository.AddAsync(entity);

            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.ProductionCost,
                entity.CostID.ToString(),
                new
                {
                    entity.WOID,
                    entity.TotalCost,
                    source = "AutoCalculate",
                    qtyProduced,
                    consumedQty,
                    rates = new { dto.MaterialUnitCost, dto.LaborCostPerUnit, dto.OverheadCostPerUnit }
                });

            return new AutoCalculateResultDto
            {
                WOID = woid,
                CostID = entity.CostID,
                QtyProduced = qtyProduced,
                TotalMaterialConsumed = consumedQty,
                MaterialCost = materialCost,
                LaborCost = laborCost,
                OverheadCost = overheadCost,
                ScrapCost = scrapCost,
                TotalCost = totalCost,
                CalculatedAt = entity.CalculatedAt
            };
        }

        // ============================================================
        // Compute profit for a WO from its latest cost record.
        // If overrideSalePrice provided, uses it for what-if scenarios
        // without persisting changes.
        // ============================================================
        public async Task<ProfitDto?> GetProfitAsync(Guid woid, decimal? overrideSalePrice = null)
        {
            var costs = await _repository.GetAllAsync(woid);
            var latest = costs.OrderByDescending(c => c.CalculatedAt).FirstOrDefault();
            if (latest is null) return null;

            var units = latest.UnitsProduced <= 0m ? 1m : latest.UnitsProduced;
            var effectiveSalePrice = overrideSalePrice ?? latest.SalePrice;

            var costPerUnit = latest.TotalCost / units;

            decimal? totalRevenue = null;
            decimal? totalProfit = null;
            decimal? profitPerUnit = null;
            decimal? marginPct = null;
            string? notes = null;

            if (effectiveSalePrice.HasValue)
            {
                totalRevenue = effectiveSalePrice.Value * units;
                totalProfit = totalRevenue.Value - latest.TotalCost;
                profitPerUnit = effectiveSalePrice.Value - costPerUnit;
                marginPct = totalRevenue.Value > 0
                    ? Math.Round((totalProfit.Value / totalRevenue.Value) * 100m, 2)
                    : 0m;

                if (overrideSalePrice.HasValue)
                    notes = "Computed with override sale price (not persisted).";
            }
            else
            {
                notes = "Sale price not set. Use POST /productioncosts/{woid}/sale-price to set, or pass ?salePrice= for a preview.";
            }

            return new ProfitDto
            {
                WOID = woid,
                CostID = latest.CostID,
                UnitsProduced = units,
                TotalCost = latest.TotalCost,
                TotalRevenue = totalRevenue,
                TotalProfit = totalProfit,
                CostPerUnit = Math.Round(costPerUnit, 4),
                SalePricePerUnit = effectiveSalePrice,
                ProfitPerUnit = profitPerUnit.HasValue ? Math.Round(profitPerUnit.Value, 4) : null,
                ProfitMarginPercent = marginPct,
                MaterialCost = latest.MaterialCost,
                LaborCost = latest.LaborCost,
                OverheadCost = latest.OverheadCost,
                ScrapCost = latest.ScrapCost,
                CalculatedAt = latest.CalculatedAt,
                Notes = notes
            };
        }
    }
}