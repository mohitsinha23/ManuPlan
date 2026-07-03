using ManuPlan.WorkExecution.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.WorkExecution.Data
{
    public class WorkExecutionDbContext : DbContext
    {
        public WorkExecutionDbContext(DbContextOptions<WorkExecutionDbContext> options) : base(options)
        {
        }

        public DbSet<WorkOrder> WorkOrders { get; set; }
        public DbSet<WorkOperation> Operations { get; set; }
        public DbSet<ProductionLog> ProductionLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WorkOrder>()
                .Property(e => e.Status)
                .HasConversion<String>();

            modelBuilder.Entity<WorkOperation>()
                .Property(e => e.Status)
                .HasConversion<String>();

            modelBuilder.Entity<ProductionLog>()
                .Property(e => e.EventType)
                .HasConversion<String>();

            modelBuilder.Entity<WorkOperation>()
                .HasIndex(e => new { e.WOID, e.OpSeq })
                .IsUnique();

            modelBuilder.Entity<WorkOperation>()
                .HasOne(o => o.WorkOrder)
                .WithMany(w => w.Operations)
                .HasForeignKey(o => o.WOID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProductionLog>()
                .HasOne(p => p.WorkOrder)
                .WithMany(w => w.ProductionLogs)
                .HasForeignKey(p => p.WOID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProductionLog>()
                .HasOne(p => p.Operation)
                .WithMany(o => o.ProductionLogs)
                .HasForeignKey(p => p.OpID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
