using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ManuPlan.QualityManagement.Data;

namespace ManuPlan.QualityManagement;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<InspectionPlan> InspectionPlans => Set<InspectionPlan>();
    public DbSet<InspectionResult> InspectionResults => Set<InspectionResult>();
    public DbSet<NonConformance> NonConformances => Set<NonConformance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new InspectionPlanConfiguration());
        modelBuilder.ApplyConfiguration(new InspectionResultConfiguration());
        modelBuilder.ApplyConfiguration(new NonConformanceConfiguration());
    }
}

internal class InspectionPlanConfiguration : IEntityTypeConfiguration<InspectionPlan>
{
    public void Configure(EntityTypeBuilder<InspectionPlan> builder)
    {
        builder.HasKey(p => p.PlanID);

        builder.Property(p => p.ProductID).IsRequired();
        builder.Property(p => p.Stage).HasConversion<string>().IsRequired();
        builder.Property(p => p.SamplingRuleJSON).IsRequired();
        builder.Property(p => p.TestsJSON).IsRequired();
        builder.Property(p => p.CreatedByFK).IsRequired();
        builder.Property(p => p.Status).HasConversion<string>().IsRequired();
    }
}

internal class InspectionResultConfiguration : IEntityTypeConfiguration<InspectionResult>
{
    public void Configure(EntityTypeBuilder<InspectionResult> builder)
    {
        builder.HasKey(r => r.ResultID);

        builder.Property(r => r.SampleID).HasMaxLength(50).IsRequired();
        builder.Property(r => r.TestResultsJSON).IsRequired();
        builder.Property(r => r.Verdict).HasConversion<string>().IsRequired();
        builder.Property(r => r.EvidenceURI).IsRequired(false);
        builder.Property(r => r.Status).HasConversion<string>().IsRequired();

        builder.HasIndex(r => r.InspectedAt);

        builder.HasOne(r => r.Plan)
               .WithMany()
               .HasForeignKey(r => r.PlanID)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

internal class NonConformanceConfiguration : IEntityTypeConfiguration<NonConformance>
{
    public void Configure(EntityTypeBuilder<NonConformance> builder)
    {
        builder.HasKey(n => n.NCID);

        builder.Property(n => n.Description).IsRequired();
        builder.Property(n => n.Severity).HasConversion<string>().IsRequired();
        builder.Property(n => n.Disposition).HasConversion<string>().IsRequired(false);
        builder.Property(n => n.CAPAJSON).IsRequired();
        builder.Property(n => n.Status).HasConversion<string>().IsRequired();
    }
}
