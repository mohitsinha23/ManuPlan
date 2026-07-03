using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Models;

using ManuPlan.IAM.Repository.Interfaces;
using ManuPlan.IAM.Helpers;

namespace ManuPlan.IAM.Services
{
    public class AuditLogService : IAuditLogService
    {
        private readonly IAuditLogRepository _auditLogRepository;
        private readonly IUserRepository _userRepository;

        public AuditLogService(
            IAuditLogRepository auditLogRepository,
            IUserRepository userRepository)
        {
            _auditLogRepository = auditLogRepository;
            _userRepository = userRepository;
        }

        public async Task<IEnumerable<AuditLogResponseDto>> GetAllAsync()
        {
            var logs = await _auditLogRepository.GetAllAsync();
            return logs.Select(l => new AuditLogResponseDto
            {
                AuditId = l.AuditId,
                UserId = l.UserId,
                Action = l.Action,
                ResourceType = l.ResourceType,
                ResourceID = l.ResourceID,
                DetailsJSON = l.DetailsJson,
                Timestamp = l.Timestamp
            });
        }

        public async Task<AuditLogResponseDto?> GetByIdAsync(Guid id)
        {
            var log = await _auditLogRepository.GetByIdAsync(id);
            if (log == null) return null;
            return new AuditLogResponseDto
            {
                AuditId = log.AuditId,
                UserId = log.UserId,
                Action = log.Action,
                ResourceType = log.ResourceType,
                ResourceID = log.ResourceID,
                DetailsJSON = log.DetailsJson,
                Timestamp = log.Timestamp
            };
        }

        public async Task<IEnumerable<AuditLogResponseDto>> GetByUserIdAsync(Guid userId)
        {
            var logs = await _auditLogRepository.GetByUserIdAsync(userId);
            return logs.Select(l => new AuditLogResponseDto
            {
                AuditId = l.AuditId,
                UserId = l.UserId,
                Action = l.Action,
                ResourceType = l.ResourceType,
                ResourceID = l.ResourceID,
                DetailsJSON = l.DetailsJson,
                Timestamp = l.Timestamp
            });
        }

        public async Task AddAsync(CreateAuditLogDto dto)
        {
            
            var userExists = await _userRepository.GetByIdAsync(dto.UserId);
            if (userExists == null)
                throw new NotFoundException(ErrorMessages.UserNotFound);


            if (string.IsNullOrEmpty(dto.ResourceID))
                throw new ValidationException(ErrorMessages.ResourceIdRequired);

            
            var auditLog = new AuditLog
            {
                UserId = dto.UserId,
                Action = dto.Action,
                ResourceType = dto.ResourceType,
                ResourceID = dto.ResourceID,
                DetailsJson = dto.DetailsJSON,
                Timestamp = DateTime.UtcNow  
            };

            await _auditLogRepository.AddAsync(auditLog);
        }
    }
}