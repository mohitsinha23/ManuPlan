using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Enums;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services.Clients;

namespace ManuPlan.CSFR.Services
{
    public class CostingReportService : ICostingReportService
    {
        private readonly IProductionCostRepository _productionCostRepository;
        private readonly IScrapRecordRepository _scrapRepository;
        private readonly ICostCenterRepository _costCenterRepository;
        private readonly IWorkOrderClient _workOrderClient;

        private static readonly IReadOnlyDictionary<CostType, CostCenterType> CostTypeToCenterType =
            new Dictionary<CostType, CostCenterType>
            {
                [CostType.Material] = CostCenterType.Production,
                [CostType.Labor] = CostCenterType.Production,
                [CostType.Overhead] = CostCenterType.Support,
                [CostType.Scrap] = CostCenterType.Production
            };

        public CostingReportService(
            IProductionCostRepository productionCostRepository,
            IScrapRecordRepository scrapRepository,
            ICostCenterRepository costCenterRepository,
              IWorkOrderClient workOrderClient

            )
        {
            _productionCostRepository = productionCostRepository;
            _scrapRepository = scrapRepository;
            _costCenterRepository = costCenterRepository;
            _workOrderClient = workOrderClient;
        }

        public async Task<VarianceDto> GetVarianceAsync(Guid woid, decimal standardCost)
        {
            if (!await _workOrderClient.ExistsAsync(woid))
                throw new ArgumentException($"WorkOrder '{woid}' does not exist.", nameof(woid));

            var actual = await _productionCostRepository.GetLatestByWorkOrderAsync(woid);
            var actualCost = actual?.TotalCost ?? 0m;
            var variance = actualCost - standardCost;
            var variancePercent = standardCost == 0m ? 0m : Math.Round((variance / standardCost) * 100m, 4);

            return new VarianceDto
            {
                WOID = woid,
                StandardCost = standardCost,
                ActualCost = actualCost,
                Variance = variance,
                VariancePercent = variancePercent
            };
        }

        public async Task<IEnumerable<GLExportLineDto>> GetGLExportAsync(DateTime? from = null, DateTime? to = null)
        {
            var costs = await _productionCostRepository.GetInRangeAsync(from, to);
            var centers = (await _costCenterRepository.GetAllAsync(EntityStatus.Active)).ToList();

            string ResolveGL(CostType costType)
            {
                if (CostTypeToCenterType.TryGetValue(costType, out var centerType))
                {
                    var match = centers.FirstOrDefault(c => c.Type == centerType);
                    if (match is not null) return match.GLAccount;
                }
                return centers.FirstOrDefault()?.GLAccount ?? $"UNMAPPED-{costType}";
            }

            var lines = new List<GLExportLineDto>();
            foreach (var c in costs)
            {
                if (c.MaterialCost > 0m)
                    lines.Add(new GLExportLineDto { WOID = c.WOID, GLAccount = ResolveGL(CostType.Material), CostType = CostType.Material, Amount = c.MaterialCost, PostedAt = c.CalculatedAt });
                if (c.LaborCost > 0m)
                    lines.Add(new GLExportLineDto { WOID = c.WOID, GLAccount = ResolveGL(CostType.Labor), CostType = CostType.Labor, Amount = c.LaborCost, PostedAt = c.CalculatedAt });
                if (c.OverheadCost > 0m)
                    lines.Add(new GLExportLineDto { WOID = c.WOID, GLAccount = ResolveGL(CostType.Overhead), CostType = CostType.Overhead, Amount = c.OverheadCost, PostedAt = c.CalculatedAt });
                if (c.ScrapCost > 0m)
                    lines.Add(new GLExportLineDto { WOID = c.WOID, GLAccount = ResolveGL(CostType.Scrap), CostType = CostType.Scrap, Amount = c.ScrapCost, PostedAt = c.CalculatedAt });
            }
            return lines;
        }

        public async Task<ScrapRateDto> GetScrapRateAsync(DateTime? from = null, DateTime? to = null)
        {
            var costs = (await _productionCostRepository.GetInRangeAsync(from, to)).ToList();
            var totalScrap = costs.Sum(c => c.ScrapCost);
            var totalProduction = costs.Sum(c => c.TotalCost);
            var rate = totalProduction == 0m ? 0m : Math.Round((totalScrap / totalProduction) * 100m, 4);

            return new ScrapRateDto
            {
                TotalScrapCost = totalScrap,
                TotalProductionCost = totalProduction,
                ScrapRatePercent = rate,
                From = from,
                To = to
            };
        }

        public async Task<CostSummaryDto> GetCostSummaryAsync(DateTime? from = null, DateTime? to = null)
        {
            var costs = (await _productionCostRepository.GetInRangeAsync(from, to)).ToList();
            return new CostSummaryDto
            {
                From = from,
                To = to,
                RecordCount = costs.Count,
                TotalMaterialCost = costs.Sum(c => c.MaterialCost),
                TotalLaborCost = costs.Sum(c => c.LaborCost),
                TotalOverheadCost = costs.Sum(c => c.OverheadCost),
                TotalScrapCost = costs.Sum(c => c.ScrapCost),
                TotalCost = costs.Sum(c => c.TotalCost)
            };
        }
    }
}
