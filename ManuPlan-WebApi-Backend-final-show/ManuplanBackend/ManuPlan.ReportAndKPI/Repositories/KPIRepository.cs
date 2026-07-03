using ManuPlan.ReportAndKPI.Data;
using ManuPlan.ReportAndKPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.ReportAndKPI.Repositories
{
    public class KPIRepository : IKPIRepository
    {
        private readonly ManuPlanDbContext _db;

        public KPIRepository(ManuPlanDbContext db) => _db = db;

        public async Task<IEnumerable<KPI>> GetAllAsync(string? reportingPeriod = null)
        {
            var query = _db.KPIs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(reportingPeriod))
                query = query.Where(k => k.ReportingPeriod == reportingPeriod);

            return await query.OrderBy(k => k.Name).ToListAsync();
        }

        public async Task<KPI?> GetByIdAsync(Guid id) =>
            await _db.KPIs.FindAsync(id);

        public async Task<KPI> AddAsync(KPI kpi)
        {
            _db.KPIs.Add(kpi);
            await _db.SaveChangesAsync();
            return kpi;
        }

        public async Task UpdateAsync(KPI kpi)
        {
            _db.KPIs.Update(kpi);
            await _db.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var entity = await _db.KPIs.FindAsync(id);
            if (entity is null) return false;
            _db.KPIs.Remove(entity);
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
