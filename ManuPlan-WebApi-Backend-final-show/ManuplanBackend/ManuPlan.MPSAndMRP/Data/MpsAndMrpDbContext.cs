using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using ManuPlan.MPSAndMRP.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.MPSAndMRP.Data
{
    public class MpsAndMrpDbContext :DbContext
    {
        public MpsAndMrpDbContext(DbContextOptions<MpsAndMrpDbContext> options) : base(options) { }

        public DbSet<MPS> MPS { get; set; }
        public DbSet<MRPRun> MRPRun { get; set; }
        public DbSet<PlannedOrder> PlannedOrder { get; set; }


        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            
            modelBuilder.Entity<MPS>()
                .Property(e => e.Status)
                .HasConversion<string>();

            
            modelBuilder.Entity<MRPRun>()
                .Property(e => e.Status)
                .HasConversion<string>();

            
            modelBuilder.Entity<PlannedOrder>()
                .Property(e => e.Status)
                .HasConversion<string>();

            
            modelBuilder.Entity<PlannedOrder>()
                .Property(e => e.SuggestedType)
                .HasConversion<string>();

            modelBuilder.Entity<PlannedOrder>()
                .HasIndex(e => new { e.RunID, e.ProductID });
        }
    }
}
