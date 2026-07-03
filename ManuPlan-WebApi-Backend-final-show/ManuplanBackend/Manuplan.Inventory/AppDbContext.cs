// ============================================================
// AppDbContext.cs — Database Gateway (EF Core DbContext)
// ============================================================
// This class is the bridge between your C# code and the SQL Server
// database. Entity Framework uses it to:
//   • Know which tables exist (the DbSet properties below)
//   • Know how columns, indexes, and foreign keys are configured
//     (the OnModelCreating method below)
//
// Every time you want to read/write from the database, EF Core goes
// through this class. You never write raw SQL — EF handles that for you.
// ============================================================

using Microsoft.EntityFrameworkCore;
using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Enums;

namespace ManuPlan.Inventory;

public class AppDbContext : DbContext
{
    // Receives database connection options from DI (configured in Program.cs).
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // --- Tables ---
    // Each DbSet<T> maps to a table in the database.
    // "Locations" → dbo.Locations table, etc.
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<InventoryRecord> Inventories => Set<InventoryRecord>();
    public DbSet<MaterialMovement> MaterialMovements => Set<MaterialMovement>();
    public DbSet<CycleCount> CycleCounts => Set<CycleCount>();
    public DbSet<LotThreshold> LotThresholds => Set<LotThreshold>();
    public DbSet<StockAlert> StockAlerts => Set<StockAlert>();

    // OnModelCreating runs once at startup. It's where we tell EF Core
    // exactly how to create the database schema — column types, indexes,
    // foreign key rules, etc. Think of it as the "schema definition" file.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // --- Location table ---
        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasKey(e => e.LocationID);                          // Primary key
            entity.Property(e => e.Name).IsRequired().HasMaxLength(150); // Name is mandatory, max 150 chars
            entity.Property(e => e.Type).HasConversion<string>();      // Store enum as text ("Warehouse") not int
            entity.Property(e => e.Status).HasConversion<string>();    // Store enum as text ("Active") not int
        });

        // --- Inventory (InventoryRecord) table ---
        modelBuilder.Entity<InventoryRecord>(entity =>
        {
            entity.HasKey(e => e.InventoryID);
            // Composite index: speeds up lookups by product + lot/batch number together.
            entity.HasIndex(e => new { e.ProductID, e.LotBatch });
            // Use decimal(18,4) for quantities so we can store fractions (e.g. 10.5000 kg).
            entity.Property(e => e.QuantityOnHand).HasColumnType("decimal(18,4)");
            entity.Property(e => e.QuantityReserved).HasColumnType("decimal(18,4)");
            entity.Property(e => e.ReorderPoint).HasColumnType("decimal(18,4)");
            // Foreign key to Location. Restrict = cannot delete a location that still has inventory.
            entity.HasOne(e => e.Location)
                  .WithMany(l => l.Inventories)
                  .HasForeignKey(e => e.LocationID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // --- MaterialMovement table ---
        modelBuilder.Entity<MaterialMovement>(entity =>
        {
            entity.HasKey(e => e.MoveID);
            entity.Property(e => e.LotBatch).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Quantity).HasColumnType("decimal(18,4)");
            entity.Property(e => e.Reason).HasConversion<string>();  // e.g. "WOIssue" in DB
            entity.Property(e => e.Status).HasConversion<string>(); // e.g. "Posted" in DB
            // A movement can come FROM a location (nullable — goods receipt has no "from").
            entity.HasOne(e => e.FromLocation)
                  .WithMany(l => l.FromMovements)
                  .HasForeignKey(e => e.FromLocationID)
                  .OnDelete(DeleteBehavior.Restrict);
            // A movement can go TO a location (nullable — scrap disposal has no "to").
            entity.HasOne(e => e.ToLocation)
                  .WithMany(l => l.ToMovements)
                  .HasForeignKey(e => e.ToLocationID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // --- CycleCount table ---
        modelBuilder.Entity<CycleCount>(entity =>
        {
            entity.HasKey(e => e.CountID);
            entity.Property(e => e.CountedQty).HasColumnType("decimal(18,4)");
            entity.Property(e => e.Discrepancy).HasColumnType("decimal(18,4)");
            entity.Property(e => e.Status).HasConversion<string>(); // e.g. "Pending" in DB
            entity.HasOne(e => e.Location)
                  .WithMany(l => l.CycleCounts)
                  .HasForeignKey(e => e.LocationID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // --- LotThreshold table ---
        modelBuilder.Entity<LotThreshold>(entity =>
        {
            entity.HasKey(e => e.ThresholdID);
            entity.HasIndex(e => new { e.ProductID, e.LocationID, e.LotBatch }).IsUnique();
            entity.Property(e => e.ThresholdQuantity).HasColumnType("decimal(18,4)");
            entity.Property(e => e.LotBatch).IsRequired().HasMaxLength(100);
            entity.HasOne(e => e.Location)
                  .WithMany()
                  .HasForeignKey(e => e.LocationID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // --- StockAlert table ---
        modelBuilder.Entity<StockAlert>(entity =>
        {
            entity.HasKey(e => e.AlertID);
            entity.HasIndex(e => new { e.ProductID, e.Status });
            entity.HasIndex(e => e.CreatedAt);
            entity.Property(e => e.RequiredQuantity).HasColumnType("decimal(18,4)");
            entity.Property(e => e.CurrentStock).HasColumnType("decimal(18,4)");
            entity.Property(e => e.StillNeeded).HasColumnType("decimal(18,4)");
            entity.Property(e => e.LotBatch).IsRequired().HasMaxLength(100);
            entity.Property(e => e.AlertType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.HasOne(e => e.Location)
                  .WithMany()
                  .HasForeignKey(e => e.LocationID)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
