using System.Reflection.Emit;
using ManuPlan.ReportAndKPI.Enums;
using ManuPlan.ReportAndKPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.ReportAndKPI.Data
{
    public class ManuPlanDbContext : DbContext
    {
        public ManuPlanDbContext(DbContextOptions<ManuPlanDbContext> options) : base(options) { }

        public DbSet<Report> Reports => Set<Report>();
        public DbSet<KPI> KPIs => Set<KPI>();
        public DbSet<AuditPackage> AuditPackages => Set<AuditPackage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Report>(e =>
            {
                e.Property(r => r.Scope)
                    .HasConversion<string>()
                    .HasMaxLength(20);

                e.HasIndex(r => r.Scope);
                e.HasIndex(r => r.GeneratedAt);
                e.HasIndex(r => r.GeneratedByFK);
            });

            modelBuilder.Entity<KPI>(e =>
            {
                e.HasIndex(k => k.Name);
                e.HasIndex(k => k.ReportingPeriod);
            });

            modelBuilder.Entity<AuditPackage>(e =>
            {
                e.HasIndex(a => a.PeriodStart);
                e.HasIndex(a => a.PeriodEnd);
                e.HasIndex(a => a.GeneratedAt);
            });
        }
    }
}
