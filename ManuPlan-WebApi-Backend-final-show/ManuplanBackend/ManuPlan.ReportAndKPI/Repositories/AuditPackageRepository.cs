using ManuPlan.ReportAndKPI.Data;
using ManuPlan.ReportAndKPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.ReportAndKPI.Repositories
{
    public class AuditPackageRepository : IAuditPackageRepository
    {
        private readonly ManuPlanDbContext _db;

        public AuditPackageRepository(ManuPlanDbContext db) => _db = db;

        public async Task<IEnumerable<AuditPackage>> GetAllAsync(DateTime? from = null, DateTime? to = null)
        {
            var query = _db.AuditPackages.AsNoTracking().AsQueryable();

            if (from.HasValue)
                query = query.Where(p => p.PeriodStart >= from.Value);

            if (to.HasValue)
                query = query.Where(p => p.PeriodEnd <= to.Value);

            return await query.OrderByDescending(p => p.GeneratedAt).ToListAsync();
        }

        public async Task<AuditPackage?> GetByIdAsync(Guid id) =>
            await _db.AuditPackages.FindAsync(id);

        public async Task<AuditPackage> AddAsync(AuditPackage package)
        {
            _db.AuditPackages.Add(package);
            await _db.SaveChangesAsync();
            return package;
        }

        public async Task UpdateAsync(AuditPackage package)
        {
            _db.AuditPackages.Update(package);
            await _db.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var entity = await _db.AuditPackages.FindAsync(id);
            if (entity is null) return false;
            _db.AuditPackages.Remove(entity);
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
