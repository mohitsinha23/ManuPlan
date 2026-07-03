using System.Text.Json;
using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Enums;
using ManuPlan.ProductBOM.Models;
using ManuPlan.ProductBOM.Repositories.Interfaces;
using ManuPlan.ProductBOM.Services.Clients;
using ManuPlan.ProductBOM.Services.Interfaces;
using ManuPlan.ProductBOM.Helpers;

namespace ManuPlan.ProductBOM.Services.Implementation
{
    public class BOMService : IBOMService
    {
        private readonly IBOMRepository      _bomRepository;
        private readonly IProductRepository  _productRepository;
        private readonly IAuditService       _audit;
        private readonly ILogger<BOMService> _logger;

        public BOMService(
            IBOMRepository      bomRepository,
            IProductRepository  productRepository,
            IAuditService       audit,
            ILogger<BOMService> logger)
        {
            _bomRepository     = bomRepository;
            _productRepository = productRepository;
            _audit             = audit;
            _logger            = logger;
        }

        public async Task<IEnumerable<BOMResponseDto>> GetAllBOMsAsync()
        {
            var boms = await _bomRepository.GetAllAsync();
            var result = new List<BOMResponseDto>();
            foreach (var b in boms)
            {
                var lines = JsonSerializer.Deserialize<List<BOMLine>>(b.LinesJSON) ?? new List<BOMLine>();
                var enrichedLines = await EnrichBOMLinesAsync(lines);
                result.Add(new BOMResponseDto
                {
                    BOMID = b.BOMID,
                    ProductID = b.ProductID,
                    ProductTitle = b.Product?.Title,
                    ProductSKU = b.Product?.SKU,
                    Version = b.Version,
                    Lines = enrichedLines,
                    EffectiveFrom = b.EffectiveFrom,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt
                });
            }
            return result;
        }

        public async Task<BOMResponseDto?> GetBOMByIdAsync(Guid id)
        {
            var bom = await _bomRepository.GetByIdAsync(id);
            if (bom == null) return null;
            var lines = JsonSerializer.Deserialize<List<BOMLine>>(bom.LinesJSON) ?? new List<BOMLine>();
            var enrichedLines = await EnrichBOMLinesAsync(lines);
            return new BOMResponseDto
            {
                BOMID = bom.BOMID,
                ProductID = bom.ProductID,
                ProductTitle = bom.Product?.Title,
                ProductSKU = bom.Product?.SKU,
                Version = bom.Version,
                Lines = enrichedLines,
                EffectiveFrom = bom.EffectiveFrom,
                Status = bom.Status,
                CreatedAt = bom.CreatedAt
            };
        }

        public async Task<IEnumerable<BOMResponseDto>> GetBOMsByProductIdAsync(Guid productId)
        {
            var boms = await _bomRepository.GetByProductIdAsync(productId);
            var result = new List<BOMResponseDto>();
            foreach (var b in boms)
            {
                var lines = JsonSerializer.Deserialize<List<BOMLine>>(b.LinesJSON) ?? new List<BOMLine>();
                var enrichedLines = await EnrichBOMLinesAsync(lines);
                result.Add(new BOMResponseDto
                {
                    BOMID = b.BOMID,
                    ProductID = b.ProductID,
                    ProductTitle = b.Product?.Title,
                    ProductSKU = b.Product?.SKU,
                    Version = b.Version,
                    Lines = enrichedLines,
                    EffectiveFrom = b.EffectiveFrom,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt
                });
            }
            return result;
        }

        public async Task AddBOMAsync(CreateBOMDto dto)
        {
            
            var product = await _productRepository.GetByIdAsync(dto.ProductID);
            if (product == null)
                throw new NotFoundException(ErrorMessages.ProductNotFound);

            
            var existing = await _bomRepository.GetByProductIdAsync(dto.ProductID);
            if (existing.Any(b => b.Version == dto.Version))
                throw new ConflictException(ErrorMessages.BomVersionExists);

            
            foreach (var line in dto.Lines)
            {
                var component = await _productRepository.GetByIdAsync(line.ComponentID);
                if (component == null)
                    throw new NotFoundException($"Component with ID '{line.ComponentID}' not found!");
            }

            var bom = new BOM
            {
                BOMID = Guid.NewGuid(),
                ProductID = dto.ProductID,
                Version = dto.Version,
                LinesJSON = JsonSerializer.Serialize(dto.Lines),
                EffectiveFrom = dto.EffectiveFrom,
                Status = BOMStatus.Active,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _bomRepository.AddAsync(bom);

            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.BOM,
                bom.BOMID.ToString(),
                new { bom.ProductID, bom.Version, lineCount = dto.Lines.Count, status = bom.Status.ToString() });
        }

        public async Task UpdateBOMAsync(Guid id, CreateBOMDto dto)
        {
            var existing = await _bomRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.BomNotFound);

            existing.Version = dto.Version;
            existing.LinesJSON = JsonSerializer.Serialize(dto.Lines);
            existing.EffectiveFrom = dto.EffectiveFrom;
            existing.UpdatedAt = DateTime.UtcNow;

            await _bomRepository.UpdateAsync(existing);

            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.BOM,
                id.ToString(),
                new { existing.ProductID, newVersion = dto.Version, lineCount = dto.Lines.Count });
        }

        public async Task UpdateBOMStatusAsync(Guid id, UpdateBOMStatusDto dto)
        {
            var existing = await _bomRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.BomNotFound);

            var oldStatus = existing.Status;

            existing.Status = dto.Status;
            existing.UpdatedAt = DateTime.UtcNow;

            await _bomRepository.UpdateAsync(existing);

            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.BOM,
                id.ToString(),
                new { oldStatus = oldStatus.ToString(), newStatus = dto.Status.ToString() });
        }

        public async Task DeleteBOMAsync(Guid id)
        {
            var existing = await _bomRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.BomNotFound);

            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.BOM,
                id.ToString(),
                new { existing.ProductID, existing.Version });

            await _bomRepository.DeleteAsync(id);
        }

        
        public async Task<BOMExplosionResultDto> ExplodeBOMAsync(Guid rootProductId, decimal rootQty)
        {
            if (rootQty <= 0)
                throw new ArgumentException("Quantity must be greater than zero.", nameof(rootQty));

            var rootProduct = await _productRepository.GetByIdAsync(rootProductId);
            if (rootProduct == null)
                throw new Exception($"Root product {rootProductId} not found.");

            var result = new BOMExplosionResultDto
            {
                RootProductID = rootProductId,
                RootProductSKU = rootProduct.SKU,
                RootProductTitle = rootProduct.Title,
                RootQty = rootQty
            };

            
            var rawAgg = new Dictionary<Guid, ExplodedRequirement>();
            var compAgg = new Dictionary<Guid, ExplodedRequirement>();
            var maxDepth = 0;

            
            var pathSet = new HashSet<Guid>();

            await ExplodeRecursive
            (
                rootProductId, rootQty, level: 0, isRoot: true,
                pathSet, rawAgg, compAgg, result.Warnings,
                updateDepth: d => { if (d > maxDepth) maxDepth = d; }
            );

            result.Components = compAgg.Values.OrderBy(c => c.ProductSKU).ToList();
            result.RawMaterials = rawAgg.Values.OrderBy(r => r.ProductSKU).ToList();
            result.MaxDepth = maxDepth;

            return result;
        }

        private async Task ExplodeRecursive(Guid productId,decimal qtyNeeded,int level,bool isRoot,HashSet<Guid> pathSet,
            Dictionary<Guid, ExplodedRequirement> rawAgg,
            Dictionary<Guid, ExplodedRequirement> compAgg,
            List<string> warnings,
            Action<int> updateDepth
        )
        {
            updateDepth(level);

            
            if (pathSet.Contains(productId))
            {
                _logger.LogWarning(
                    "Circular BOM reference detected at product {ProductId} (level {Level}). Branch skipped.",
                    productId, level);
                warnings.Add($"Circular BOM reference detected at product {productId} (level {level}). Branch skipped.");
                return;
            }

            var product = await _productRepository.GetByIdAsync(productId);
            if (product == null)
            {
                warnings.Add($"Product {productId} not found at level {level}. Branch skipped.");
                return;
            }

            if (product.ProductType == Enums.ProductType.Raw)
            {
                AggregateRequirement(rawAgg, product, qtyNeeded, level);
                return;
            }


            if (!isRoot)
                AggregateRequirement(compAgg, product, qtyNeeded, level);


            var allBoms = await _bomRepository.GetByProductIdAsync(productId);
            var activeBom = allBoms.FirstOrDefault(b => b.Status == Enums.BOMStatus.Active);

            if (activeBom == null)
            {
                if (!isRoot)
                {
                    warnings.Add(
                        $"No active BOM found for component '{product.SKU}' ({product.Title}) at level {level}. " +
                        "Cannot explode further. Treat as bought-out component.");
                }
                else
                {
                    throw new Exception($"No active BOM found for root product '{product.SKU}'. Cannot perform explosion.");
                }
                return;
            }

            var lines = JsonSerializer.Deserialize<List<BOMLine>>(activeBom.LinesJSON) ?? new List<BOMLine>();
            if (lines.Count == 0)
            {
                warnings.Add($"Active BOM for '{product.SKU}' has no lines. Cannot explode further.");
                return;
            }


            pathSet.Add(productId);
            try
            {
                foreach (var line in lines)
                {
                    var scrappedQty = qtyNeeded * line.QtyPer * (1m + line.ScrapFactor);
                    await ExplodeRecursive(
                        line.ComponentID, scrappedQty, level + 1, isRoot: false,
                        pathSet, rawAgg, compAgg, warnings, updateDepth);
                }
            }
            finally
            {
                pathSet.Remove(productId);
            }
        }

        private static void AggregateRequirement(
            Dictionary<Guid, ExplodedRequirement> map,
            Models.Product product,
            decimal qty,
            int level)
        {
            if (map.TryGetValue(product.ProductID, out var existing))
            {
                existing.TotalQty += qty;
                if (level > existing.DeepestLevel)
                    existing.DeepestLevel = level;
            }
            else
            {
                map[product.ProductID] = new ExplodedRequirement
                {
                    ProductID = product.ProductID,
                    ProductSKU = product.SKU,
                    ProductTitle = product.Title,
                    ProductType = product.ProductType.ToString(),
                    UnitOfMeasure = product.UnitOfMeasure,
                    TotalQty = qty,
                    DeepestLevel = level
                };
            }
        }

        private async Task<List<BOMLineEnrichedDto>> EnrichBOMLinesAsync(List<BOMLine> lines)
        {
            var enriched = new List<BOMLineEnrichedDto>();
            foreach (var line in lines)
            {
                var product = await _productRepository.GetByIdAsync(line.ComponentID);
                var componentType = product?.ProductType.ToString() ?? "Raw";
                enriched.Add(new BOMLineEnrichedDto
                {
                    ComponentID = line.ComponentID,
                    QtyPer = line.QtyPer,
                    ScrapFactor = line.ScrapFactor,
                    ReferenceDesignator = line.ReferenceDesignator,
                    ComponentType = componentType
                });
            }
            return enriched;
        }
    }
}