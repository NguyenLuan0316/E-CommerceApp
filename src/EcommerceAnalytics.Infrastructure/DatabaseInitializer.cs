using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using Microsoft.EntityFrameworkCore;

namespace EcommerceAnalytics.Infrastructure;

public sealed class DatabaseInitializer(IDbContextFactory<AppDbContext> factory, AppPaths paths) : IDatabaseInitializer
{
    public static readonly Guid DefaultShopId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        paths.EnsureDirectories();
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        if ((await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
            await BackupAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        if (!await db.Shops.AnyAsync(cancellationToken))
        {
            db.Shops.Add(new Shop { Id = DefaultShopId, Name = "Cửa hàng mặc định", Marketplace = "Shopee" });
            db.ComparisonRules.AddRange(ComparisonDateResolver.Defaults());
            await db.SaveChangesAsync(cancellationToken);
        }
        await BackfillLegacyCalculationBatchesAsync(db, cancellationToken);
    }

    private static async Task BackfillLegacyCalculationBatchesAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var batchIds = await db.ImportBatches.AsNoTracking()
            .Where(x => !db.BatchCalculationSummaries.Any(summary => summary.ImportBatchId == x.Id))
            .Select(x => new { x.Id, x.ShopId })
            .ToListAsync(cancellationToken);

        foreach (var batch in batchIds)
        {
            var selectedProducts = await db.Products.AsNoTracking()
                .Where(x => x.ShopId == batch.ShopId && x.IsIncludedInCalculation && !x.IsArchived)
                .OrderBy(x => x.ExternalProductCode)
                .ToListAsync(cancellationToken);
            var snapshots = await db.ProductMetricSnapshots.AsNoTracking()
                .Where(x => x.ImportBatchId == batch.Id)
                .ToDictionaryAsync(x => x.ProductId, cancellationToken);
            var metrics = new List<ProductMetric>(selectedProducts.Count);
            foreach (var product in selectedProducts)
            {
                var hasData = snapshots.TryGetValue(product.Id, out var snapshot);
                var detail = new BatchProductCalculationDetail
                {
                    ImportBatchId = batch.Id,
                    ProductId = product.Id,
                    ProductCode = product.ExternalProductCode,
                    ProductName = product.DisplayName,
                    RevenueOrdered = hasData ? snapshot!.RevenueOrdered : null,
                    ProductViews = hasData ? snapshot!.ProductViews : null,
                    ProductClicks = hasData ? snapshot!.ProductClicks : null,
                    OrdersPlaced = hasData ? snapshot!.OrdersPlaced : null,
                    HasData = hasData
                };
                db.BatchProductCalculationDetails.Add(detail);
                metrics.Add(new ProductMetric(detail.ProductId, detail.ProductCode, detail.ProductName, detail.RevenueOrdered, detail.ProductViews, detail.ProductClicks, detail.OrdersPlaced, detail.HasData));
            }

            var result = KpiCalculator.Aggregate(metrics);
            db.BatchCalculationSummaries.Add(new BatchCalculationSummary
            {
                ImportBatchId = batch.Id,
                RevenueOrdered = result.RevenueOrdered,
                ProductViews = result.ProductViews,
                ProductClicks = result.ProductClicks,
                OrdersPlaced = result.OrdersPlaced,
                SelectedProductCount = result.SelectedProductCount,
                ProductWithDataCount = result.ProductWithDataCount,
                MissingProductCount = result.MissingProductCount
            });
        }

        if (batchIds.Count > 0) await db.SaveChangesAsync(cancellationToken);
    }

    public async Task BackupAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(paths.DatabasePath)) return;
        paths.EnsureDirectories();
        var destination = Path.Combine(paths.BackupDirectory, $"analytics-{DateTime.Now:yyyyMMdd-HHmmss}.db");
        await using var source = new FileStream(paths.DatabasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 81920, true);
        await using var target = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await source.CopyToAsync(target, cancellationToken);
    }
}
