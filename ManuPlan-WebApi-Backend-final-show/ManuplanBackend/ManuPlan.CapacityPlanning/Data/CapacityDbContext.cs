using ManuPlan.CapacityPlanning.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.CapacityPlanning.Data
{
    public class CapacityDbContext : DbContext
    {
        public CapacityDbContext(DbContextOptions<CapacityDbContext> options) : base(options) { }

        public DbSet<WorkCenter> WorkCenters { get; set; }

        public DbSet<ResourceAllocation> ResourceAllocations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WorkCenter>()
                .Property(e => e.Type)
                .HasConversion<string>();

            modelBuilder.Entity<WorkCenter>()
                .Property(e => e.Status)
                .HasConversion<string>();

            modelBuilder.Entity<ResourceAllocation>()
                .Property(e => e.Status)
                .HasConversion<string>();

            modelBuilder.Entity<WorkCenter>()
                .HasIndex(e => e.Name)
                .IsUnique();

        }
    }
}
