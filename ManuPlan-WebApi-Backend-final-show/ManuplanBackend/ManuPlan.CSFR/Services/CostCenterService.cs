using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Enums;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services.Clients;

namespace ManuPlan.CSFR.Services
{
    public class CostCenterService : ICostCenterService
    {
        private readonly ICostCenterRepository _repository;
        private readonly IAuditService _audit;

        public CostCenterService(ICostCenterRepository repository, IAuditService audit)
        {
            _repository = repository;
            _audit = audit;
        }

        public Task<IEnumerable<CostCenter>> GetAllAsync(EntityStatus? status = null)
            => _repository.GetAllAsync(status);

        public Task<CostCenter?> GetByIdAsync(Guid id)
            => _repository.GetByIdAsync(id);

        public async Task<CostCenter> CreateAsync(CostCenterCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.GLAccount))
                throw new ArgumentException("GLAccount is required.", nameof(dto));

            var existing = await _repository.GetByGLAccountAsync(dto.GLAccount);
            if (existing is not null)
                throw new ArgumentException($"A cost center with GLAccount '{dto.GLAccount}' already exists.", nameof(dto));

            var entity = new CostCenter
            {
                CostCenterID = Guid.NewGuid(),
                Name = dto.Name,
                Type = dto.Type,
                GLAccount = dto.GLAccount,
                Status = dto.Status
            };
            await _repository.AddAsync(entity);
            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.CostCenter,
                entity.CostCenterID.ToString(),
                new { entity.Name, entity.GLAccount, type = entity.Type.ToString(), status = entity.Status.ToString() });
            return entity;
        }

        public async Task<bool> UpdateAsync(Guid id, CostCenterUpdateDto dto)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity is null) return false;

            if (!string.Equals(entity.GLAccount, dto.GLAccount, StringComparison.Ordinal))
            {
                var clash = await _repository.GetByGLAccountAsync(dto.GLAccount);
                if (clash is not null && clash.CostCenterID != id)
                    throw new ArgumentException($"A cost center with GLAccount '{dto.GLAccount}' already exists.", nameof(dto));
            }

            entity.Name = dto.Name;
            entity.Type = dto.Type;
            entity.GLAccount = dto.GLAccount;
            entity.Status = dto.Status;

            await _repository.UpdateAsync(entity);
            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.CostCenter,
                id.ToString(),
                new { dto.Name, dto.GLAccount, status = dto.Status.ToString() });
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.CostCenter,
                id.ToString(),
                new { id });
            return await _repository.DeleteAsync(id);
        }
    }
}
