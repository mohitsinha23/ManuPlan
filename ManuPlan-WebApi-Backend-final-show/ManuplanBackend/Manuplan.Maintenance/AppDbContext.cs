using Microsoft.EntityFrameworkCore;
using ManuPlan.Maintenance.Data;
using ManuPlan.Maintenance.Enums;

namespace ManuPlan.Maintenance;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<MaintenancePlan> MaintenancePlans => Set<MaintenancePlan>();
    public DbSet<MaintenanceWO> MaintenanceWOs => Set<MaintenanceWO>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MaintenancePlan>(entity =>
        {
            entity.HasKey(e => e.MaintID);
            entity.Property(e => e.TaskListJSON).IsRequired();
            entity.Property(e => e.Status).HasConversion<string>();
            entity.HasIndex(e => e.WorkCenterID);
        });

        modelBuilder.Entity<MaintenanceWO>(entity =>
        {
            entity.HasKey(e => e.MWOID);
            entity.Property(e => e.DowntimeMinutes).HasDefaultValue(0);
            entity.Property(e => e.Status).HasConversion<string>();
            entity.HasIndex(e => e.WorkCenterID);
            entity.HasIndex(e => e.Status);
            entity.HasOne(e => e.MaintenancePlan)
                  .WithMany(p => p.MaintenanceWOs)
                  .HasForeignKey(e => e.MaintID)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
