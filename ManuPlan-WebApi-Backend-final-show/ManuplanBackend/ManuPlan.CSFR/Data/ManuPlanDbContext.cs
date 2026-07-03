using ManuPlan.CSFR.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.CSFR.Data
{
    public class ManuPlanDbContext : DbContext
    {
        public ManuPlanDbContext(DbContextOptions<ManuPlanDbContext> options)
            : base(options)
        {
        }

        public DbSet<CostCenter> CostCenters => Set<CostCenter>();
        public DbSet<ProductionCost> ProductionCosts => Set<ProductionCost>();
        public DbSet<ScrapRecord> ScrapRecords => Set<ScrapRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<CostCenter>(e =>
            {
                e.Property(c => c.Type).HasConversion<string>().HasMaxLength(50);
                e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(c => c.GLAccount).IsUnique();
                e.HasIndex(c => c.Status);
            });

            modelBuilder.Entity<ProductionCost>(e =>
            {
                e.HasIndex(p => p.WOID);
                e.HasIndex(p => new { p.WOID, p.CalculatedAt });
                e.HasIndex(p => p.CalculatedAt);
            });

            modelBuilder.Entity<ScrapRecord>(e =>
            {
                e.HasIndex(s => s.WOID);
                e.HasIndex(s => s.ProductID);
                e.HasIndex(s => new { s.WOID, s.RecordedAt });
                e.HasIndex(s => s.RecordedAt);
            });
        }
    }
}
