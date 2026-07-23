using EcommerceAnalytics.Domain;
using Microsoft.EntityFrameworkCore;

namespace EcommerceAnalytics.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<RawImportRow> RawImportRows => Set<RawImportRow>();
    public DbSet<ProductMetricSnapshot> ProductMetricSnapshots => Set<ProductMetricSnapshot>();
    public DbSet<BatchCalculationSummary> BatchCalculationSummaries => Set<BatchCalculationSummary>();
    public DbSet<BatchProductCalculationDetail> BatchProductCalculationDetails => Set<BatchProductCalculationDetail>();
    public DbSet<ComparisonRule> ComparisonRules => Set<ComparisonRule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Shop>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Marketplace).HasMaxLength(100).IsRequired();
        });
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(x => new { x.ShopId, x.ExternalProductCode }).IsUnique();
            entity.Property(x => x.ExternalProductCode).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ImportedName).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.DisplayNameOverride).HasMaxLength(1000);
            entity.HasOne(x => x.Shop).WithMany(x => x.Products).HasForeignKey(x => x.ShopId).OnDelete(DeleteBehavior.Restrict);
            entity.Ignore(x => x.DisplayName);
        });
        modelBuilder.Entity<ImportBatch>(entity =>
        {
            entity.HasIndex(x => new { x.ShopId, x.FileHashSha256 });
            entity.HasIndex(x => new { x.ShopId, x.PeriodStart, x.PeriodEnd, x.Status });
            entity.Property(x => x.FileName).HasMaxLength(500).IsRequired();
            entity.Property(x => x.FileHashSha256).HasMaxLength(64).IsRequired();
            entity.Property(x => x.SourceSheetName).HasMaxLength(200).IsRequired();
            entity.HasOne(x => x.Shop).WithMany().HasForeignKey(x => x.ShopId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RawImportRow>(entity =>
        {
            entity.HasIndex(x => new { x.ImportBatchId, x.SheetName, x.RowNumber }).IsUnique();
            entity.Property(x => x.SheetName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.RawColumnsJson).IsRequired();
            entity.HasOne(x => x.ImportBatch).WithMany(x => x.RawRows).HasForeignKey(x => x.ImportBatchId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ProductMetricSnapshot>(entity =>
        {
            entity.HasIndex(x => new { x.ShopId, x.ReportDate, x.ProductId });
            entity.HasIndex(x => new { x.ImportBatchId, x.ProductId }).IsUnique();
            entity.Property(x => x.RevenueOrdered).HasConversion<string>();
            entity.HasOne(x => x.ImportBatch).WithMany(x => x.Snapshots).HasForeignKey(x => x.ImportBatchId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Product).WithMany(x => x.Snapshots).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BatchCalculationSummary>(entity =>
        {
            entity.HasKey(x => x.ImportBatchId);
            entity.Property(x => x.RevenueOrdered).HasConversion<string>();
            entity.HasOne(x => x.ImportBatch).WithOne(x => x.CalculationSummary).HasForeignKey<BatchCalculationSummary>(x => x.ImportBatchId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<BatchProductCalculationDetail>(entity =>
        {
            entity.HasIndex(x => new { x.ImportBatchId, x.ProductId }).IsUnique();
            entity.Property(x => x.ProductCode).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ProductName).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.RevenueOrdered).HasConversion<string>();
            entity.HasOne(x => x.ImportBatch).WithMany(x => x.CalculationDetails).HasForeignKey(x => x.ImportBatchId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ComparisonRule>(entity => entity.Property(x => x.Name).HasMaxLength(200).IsRequired());
    }
}
