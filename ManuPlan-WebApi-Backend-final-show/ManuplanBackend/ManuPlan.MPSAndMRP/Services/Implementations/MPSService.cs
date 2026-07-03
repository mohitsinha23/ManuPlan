using System.Security.Claims;
using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Helpers;
using ManuPlan.MPSAndMRP.Models;
using ManuPlan.MPSAndMRP.Repositories.Interfaces;
using ManuPlan.MPSAndMRP.Services.Clients;
using ManuPlan.MPSAndMRP.Services.Interfaces;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.Services.Implementations
{
    public class MPSService : IMPSService
    {

        private readonly IMPSRepository _mpsRepository;
        private readonly IAuditService _audit;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public MPSService(IMPSRepository mpsRepository, IAuditService audit, IHttpContextAccessor httpContextAccessor)
        {
            _mpsRepository = mpsRepository;
            _audit = audit;
            _httpContextAccessor = httpContextAccessor;
        }

        private Guid GetUserIdFromToken()
        {
            var userIdClaim = _httpContextAccessor
                .HttpContext?.User
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim)
                || !Guid.TryParse(userIdClaim, out var userId))
            {
                throw new BusinessRuleException(
                    "User ID claim missing or invalid in JWT token. Cannot create MPS without valid user identity.");
            }

            return userId;
        }

        public async Task<MPSResponseDTO> CreateAsync(MPSRequestDTO dto)
        {
            try
            {
                var existing = await _mpsRepository.GetByProductAndPeriodAsync(dto.ProductID.Value, dto.PeriodStart.Value, dto.PeriodEnd.Value);

                if (existing != null) throw new DuplicateEntryException($"For this product MPS already exist");


                var mps = new MPS
                {
                    ProductID = dto.ProductID.Value,
                    PeriodStart = dto.PeriodStart.Value,
                    PeriodEnd = dto.PeriodEnd.Value,
                    DemandPlanJSON = dto.DemandPlanJSON,
                    CreatedBy = GetUserIdFromToken(),
                    CreatedAt = DateTime.UtcNow,
                    Status = MPSStatus.Draft
                };

                var created = await _mpsRepository.CreateAsync(mps);

                _audit.Log(
                    AuditService.Actions.Created,
                    AuditService.Resources.MPS,
                    created.MPSID.ToString(),
                    new { created.ProductID, created.PeriodStart, created.PeriodEnd, status = "Draft" });

                return new MPSResponseDTO
                {
                    MPSID = created.MPSID,
                    ProductID = created.ProductID,
                    PeriodStart = created.PeriodStart,
                    PeriodEnd = created.PeriodEnd,
                    DemandPlanJSON = created.DemandPlanJSON,
                    CreatedBy = created.CreatedBy,
                    CreatedAt = created.CreatedAt,
                    Status = created.Status.ToString()
                };
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable. Please try again!");
            }

        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            try
            {
                _audit.Log(
                    AuditService.Actions.Deleted,
                    AuditService.Resources.MPS,
                    id.ToString(),
                    new { id });
                return await _mpsRepository.DeleteAsync(id);
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable. Please try again!");
            }
        }

        public async Task<IEnumerable<MPSResponseDTO>> GetAllAsync()
        {
            try
            {
                var records = await _mpsRepository.GetAllAsync();

                return records.Select(m => new MPSResponseDTO
                    {
                        MPSID = m.MPSID,
                        ProductID = m.ProductID,
                        PeriodStart = m.PeriodStart,
                        PeriodEnd = m.PeriodEnd,
                        DemandPlanJSON = m.DemandPlanJSON,
                        CreatedBy = m.CreatedBy,
                        CreatedAt = m.CreatedAt,
                        Status = m.Status.ToString()
                    }).ToList();
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable.Please Try Again!");
            }
        }

        public async Task<MPSResponseDTO> GetByIdAsync(Guid id)
        {
            try
            {
                var mps = await _mpsRepository.GetByIdAsync(id);

                if (mps == null) return null;

                return new MPSResponseDTO
                {
                    MPSID = mps.MPSID,
                    ProductID = mps.ProductID,
                    PeriodStart = mps.PeriodStart,
                    PeriodEnd = mps.PeriodEnd,
                    DemandPlanJSON = mps.DemandPlanJSON,
                    CreatedBy = mps.CreatedBy,
                    CreatedAt = mps.CreatedAt,
                    Status = mps.Status.ToString()
                };
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable.Please Try Again!");
            }
        }

        public async Task<MPSResponseDTO> UpdateAsync(Guid id, UpdateMPSDTO dto)
        {
            try
            {
                var mps = await _mpsRepository.GetByIdAsync(id);

                if (mps == null) return null;

                var oldStatus = mps.Status;
                mps.PeriodStart = dto.PeriodStart.Value;
                mps.PeriodEnd = dto.PeriodEnd.Value;
                mps.DemandPlanJSON = dto.DemandPlanJSON;
                mps.Status = dto.Status.Value;

                var updated = await _mpsRepository.UpdateAsync(mps);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.MPS,
                    id.ToString(),
                    new { mps.ProductID, oldStatus = oldStatus.ToString(), newStatus = dto.Status.Value.ToString() });

                return new MPSResponseDTO
                {
                    MPSID = updated.MPSID,
                    ProductID = updated.ProductID,
                    PeriodStart = updated.PeriodStart,
                    PeriodEnd = updated.PeriodEnd,
                    DemandPlanJSON = updated.DemandPlanJSON,
                    CreatedBy = updated.CreatedBy,
                    CreatedAt = updated.CreatedAt,
                    Status = updated.Status.ToString()
                };
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable. Please try again!");
            }
        }
    }
}
