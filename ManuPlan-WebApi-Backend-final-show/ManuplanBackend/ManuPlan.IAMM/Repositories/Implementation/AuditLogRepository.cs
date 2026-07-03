using ManuPlan.IAM.Data;
using ManuPlan.IAM.Models;
using ManuPlan.IAM.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using ManuPlan.IAM.Services;

namespace ManuPlan.IAM.Repositories
{
    public class AuditLogRepository : IAuditLogRepository
    {
        private readonly IAMDbContext _context;

        public AuditLogRepository(IAMDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<AuditLog>> GetAllAsync()
        {
            return await _context.AuditLogs.ToListAsync();
        }

        public async Task<AuditLog?> GetByIdAsync(Guid id)
        {
            return await _context.AuditLogs.FindAsync(id);
        }

        public async Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId)
        {
            return await _context.AuditLogs
                .Where(a => a.UserId == userId)
                .ToListAsync();
        }

        public async Task AddAsync(AuditLog auditLog)
        {
            auditLog.AuditId = Guid.NewGuid();
            auditLog.Timestamp = DateTime.UtcNow;
            await _context.AuditLogs.AddAsync(auditLog);
            await _context.SaveChangesAsync();
        }
    }
}