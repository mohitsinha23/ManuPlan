using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ManuPlan.IAM.Models;
using ManuPlan.IAM.Services;

namespace ManuPlan.IAM.Repository.Interfaces
{
    public interface IAuditLogRepository
    {
        Task<IEnumerable<AuditLog>> GetAllAsync();
        Task<AuditLog?> GetByIdAsync(Guid id);
        Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId);
        Task AddAsync(AuditLog auditLog);
    }
}
