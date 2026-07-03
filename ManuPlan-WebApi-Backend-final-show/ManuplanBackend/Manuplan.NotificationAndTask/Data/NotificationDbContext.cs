using Manuplan.NotificationAndTask.Models;
using Microsoft.EntityFrameworkCore;

namespace Manuplan.NotificationAndTask.Data
{
    public class NotificationDbContext : DbContext
    {
        public NotificationDbContext(DbContextOptions<NotificationDbContext> options)
            : base(options) { }

        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<TaskItem>     Tasks          => Set<TaskItem>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            mb.Entity<Notification>(e =>
            {
                e.HasKey(n => n.NotificationID);
                e.Property(n => n.Message).IsRequired().HasMaxLength(500);
                e.Property(n => n.EntityID).HasMaxLength(100);
                e.Property(n => n.Category).HasConversion<string>();
                e.Property(n => n.Severity).HasConversion<string>();
                e.Property(n => n.Status).HasConversion<string>();
            });

            mb.Entity<TaskItem>(e =>
            {
                e.HasKey(t => t.TaskID);
                e.ToTable("Tasks");
                e.Property(t => t.Title).IsRequired().HasMaxLength(100);
                e.Property(t => t.Description).HasMaxLength(500);
                e.Property(t => t.EntityID).HasMaxLength(100);
                e.Property(t => t.EntityType).HasConversion<string>();
                e.Property(t => t.Priority).HasConversion<string>();
                e.Property(t => t.Category).HasConversion<string>();
                e.Property(t => t.Status).HasConversion<string>();
            });
        }
    }
}
