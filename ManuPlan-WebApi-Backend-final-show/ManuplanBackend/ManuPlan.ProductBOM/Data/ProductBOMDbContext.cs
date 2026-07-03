using ManuPlan.ProductBOM.Models;
using Microsoft.EntityFrameworkCore;

namespace ManuPlan.ProductBOM.Data
{
    public class ProductBOMDbContext : DbContext
    {
        public ProductBOMDbContext(DbContextOptions<ProductBOMDbContext> options) : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<BOM> BOMs { get; set; }
        public DbSet<Routing> Routings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Enums as string
            modelBuilder.Entity<Product>()
                .Property(p => p.ProductType)
                .HasConversion<string>();

            modelBuilder.Entity<Product>()
                .Property(p => p.Status)
                .HasConversion<string>();

            modelBuilder.Entity<BOM>()
                .Property(b => b.Status)
                .HasConversion<string>();

            modelBuilder.Entity<Routing>()
                .Property(r => r.Status)
                .HasConversion<string>();

            
            modelBuilder.Entity<Product>()
                .HasIndex(p => p.SKU)
                .IsUnique();

            
            modelBuilder.Entity<BOM>()
                .HasOne(b => b.Product)
                .WithMany()
                .HasForeignKey(b => b.ProductID)
                .OnDelete(DeleteBehavior.Restrict);

            
            modelBuilder.Entity<Routing>()
                .HasOne(r => r.Product)
                .WithMany()
                .HasForeignKey(r => r.ProductID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}