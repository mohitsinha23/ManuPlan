
using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services.Clients;

namespace ManuPlan.CSFR.Services
{
    public class ScrapRecordService : IScrapRecordService
    {
        private readonly IScrapRecordRepository _repository;
        private readonly IWorkOrderClient _workOrderClient;
        private readonly IProductClient _productClient;
        private readonly IUserClient _userClient;
        private readonly IAuditService _audit;

        public ScrapRecordService(
            IScrapRecordRepository repository,
            IWorkOrderClient workOrderClient,
            IProductClient productClient,
            IUserClient userClient,
            IAuditService audit)
        {
            _repository = repository;
            _workOrderClient = workOrderClient;
            _productClient = productClient;
            _userClient = userClient;
            _audit = audit;
        }

        public Task<IEnumerable<ScrapRecord>> GetAllAsync(Guid? woid = null, Guid? productId = null, DateTime? from =
null, DateTime? to = null)
            => _repository.GetAllAsync(woid, productId, from, to);

        public Task<ScrapRecord?> GetByIdAsync(Guid id)
            => _repository.GetByIdAsync(id);

        public async Task<ScrapRecord> CreateAsync(ScrapRecordCreateDto dto)
        {
            if (dto.Qty <= 0m)
                throw new ArgumentException("Qty must be greater than zero.", nameof(dto));
            if (dto.CostImpact < 0m)
                throw new ArgumentException("CostImpact cannot be negative.", nameof(dto));

            // Cross-service validation at the module boundary.
            if (!await _workOrderClient.ExistsAsync(dto.WOID))
                throw new ArgumentException($"WorkOrder '{dto.WOID}' does not exist.", nameof(dto.WOID));
            if (!await _productClient.ExistsAsync(dto.ProductID))
                throw new ArgumentException($"Product '{dto.ProductID}' does not exist.", nameof(dto.ProductID));
            if (!await _userClient.ExistsAsync(dto.RecordedByFK))
                throw new ArgumentException($"User '{dto.RecordedByFK}' does not exist.", nameof(dto.RecordedByFK));

            var entity = new ScrapRecord
            {
                ScrapID = Guid.NewGuid(),
                WOID = dto.WOID,
                ProductID = dto.ProductID,
                Qty = dto.Qty,
                Reason = dto.Reason,
                RecordedByFK = dto.RecordedByFK,
                RecordedAt = DateTime.UtcNow,
                CostImpact = dto.CostImpact
            };
            await _repository.AddAsync(entity);
            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.ScrapRecord,
                entity.ScrapID.ToString(),
                new { entity.WOID, entity.ProductID, entity.Qty, entity.CostImpact, entity.Reason });
            return entity;
        }

        public async Task<bool> UpdateAsync(Guid id, ScrapRecordUpdateDto dto)
        {
            if (dto.Qty <= 0m)
                throw new ArgumentException("Qty must be greater than zero.", nameof(dto));
            if (dto.CostImpact < 0m)
                throw new ArgumentException("CostImpact cannot be negative.", nameof(dto));

            var entity = await _repository.GetByIdAsync(id);
            if (entity is null) return false;

            entity.Qty = dto.Qty;
            entity.Reason = dto.Reason;
            entity.CostImpact = dto.CostImpact;

            await _repository.UpdateAsync(entity);
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.ScrapRecord,
                id.ToString(),
                new { dto.Qty, dto.CostImpact, dto.Reason });
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.ScrapRecord,
                id.ToString(),
                new { id });
            return await _repository.DeleteAsync(id);
        }

        public async Task<IEnumerable<ScrapSummaryDto>> GetSummaryByProductAsync(DateTime? from = null, DateTime? to = null)
        {
            var records = await _repository.GetAllAsync(from: from, to: to);
            return records
                .GroupBy(r => r.ProductID)
                .Select(g => new ScrapSummaryDto
                {
                    ProductID = g.Key,
                    TotalQty = g.Sum(x => x.Qty),
                    TotalCostImpact = g.Sum(x => x.CostImpact),
                    RecordCount = g.Count()
                })
                .OrderByDescending(s => s.TotalCostImpact)
                .ToList();
        }

        public async Task<IEnumerable<ScrapReasonSummaryDto>> GetSummaryByReasonAsync(DateTime? from = null, DateTime? to = null)
        {
            var records = await _repository.GetAllAsync(from: from, to: to);
            return records
                .GroupBy(r => string.IsNullOrWhiteSpace(r.Reason) ? "(Unspecified)" : r.Reason!.Trim())
                .Select(g => new ScrapReasonSummaryDto
                {
                    Reason = g.Key,
                    TotalQty = g.Sum(x => x.Qty),
                    TotalCostImpact = g.Sum(x => x.CostImpact),
                    RecordCount = g.Count()
                })
                .OrderByDescending(s => s.TotalCostImpact)
                .ToList();
        }
        public async Task<ScrapRecordResponseDto?> GetByIdEnrichedAsync(Guid id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity is null) return null;

            var product = await _productClient.GetByIdAsync(entity.ProductID);
            var user = await _userClient.GetByIdAsync(entity.RecordedByFK);

            return new ScrapRecordResponseDto
            {
                ScrapID = entity.ScrapID,
                WOID = entity.WOID,
                ProductID = entity.ProductID,
                ProductTitle = product?.Title ?? "Unknown",
                Qty = entity.Qty,
                Reason = entity.Reason,
                RecordedByFK = entity.RecordedByFK,
                RecordedByName = user?.FullName ?? "Unknown",
                RecordedAt = entity.RecordedAt,
                CostImpact = entity.CostImpact
            };
        }
    }
}
