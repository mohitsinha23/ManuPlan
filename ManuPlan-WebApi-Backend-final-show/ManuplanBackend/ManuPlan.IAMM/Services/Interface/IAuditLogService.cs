using ManuPlan.IAM.DTOs;

namespace ManuPlan.IAM.Services
{
    public interface IAuditLogService
    {
        Task<IEnumerable<AuditLogResponseDto>> GetAllAsync();
        Task<AuditLogResponseDto?> GetByIdAsync(Guid id);
        Task<IEnumerable<AuditLogResponseDto>> GetByUserIdAsync(Guid userId);
        Task AddAsync(CreateAuditLogDto dto);
    }
}