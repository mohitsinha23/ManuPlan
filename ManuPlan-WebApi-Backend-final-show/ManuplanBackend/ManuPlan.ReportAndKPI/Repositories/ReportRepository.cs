using ManuPlan.ReportAndKPI.Data;
using ManuPlan.ReportAndKPI.Enums;
using ManuPlan.ReportAndKPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.ReportAndKPI.Repositories
{
    public class ReportRepository : IReportRepository
    {
        private readonly ManuPlanDbContext _db;

        public ReportRepository(ManuPlanDbContext db) => _db = db;

        public async Task<IEnumerable<Report>> GetAllAsync(ReportScope? scope = null, DateTime? from = null, DateTime? to = null)
        {
            var query = _db.Reports.AsNoTracking().AsQueryable();

            if (scope.HasValue)
                query = query.Where(r => r.Scope == scope.Value);

            if (from.HasValue)
                query = query.Where(r => r.GeneratedAt >= from.Value);

            if (to.HasValue)
                query = query.Where(r => r.GeneratedAt <= to.Value);

            return await query.OrderByDescending(r => r.GeneratedAt).ToListAsync();
        }

        public async Task<Report?> GetByIdAsync(Guid id) =>
            await _db.Reports.FindAsync(id);

        public async Task<Report> AddAsync(Report report)
        {
            _db.Reports.Add(report);
            await _db.SaveChangesAsync();
            return report;
        }

        public async Task UpdateAsync(Report report)
        {
            _db.Reports.Update(report);
            await _db.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var entity = await _db.Reports.FindAsync(id);
            if (entity is null) return false;
            _db.Reports.Remove(entity);
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
