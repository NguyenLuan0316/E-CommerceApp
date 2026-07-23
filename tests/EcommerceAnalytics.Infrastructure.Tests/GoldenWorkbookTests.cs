using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using EcommerceAnalytics.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EcommerceAnalytics.Infrastructure.Tests;

public sealed class GoldenWorkbookTests
{
    [Fact]
    public async Task RealWorkbook_HasExpectedShapeAndKpisWithoutDoubleCounting()
    {
        var path = FindSample();
        var analyzer = new ClosedXmlWorkbookAnalyzer();
        var preview = await analyzer.AnalyzeAsync(path, new());

        Assert.Equal(7, preview.Sheets.Count);
        Assert.Equal("Sản Phẩm Hiệu Quả Tốt", preview.SourceSheetName);
        var source = Assert.Single(preview.Sheets, x => x.Name == preview.SourceSheetName);
        Assert.Equal(334, source.RowCount);
        Assert.Equal(117, source.CanonicalRows);
        Assert.Equal(217, source.VariantRows);
        Assert.Equal(117, preview.UniqueProductCount);
        Assert.Equal(new DateOnly(2026, 7, 22), preview.PeriodStart);
        Assert.Equal(new DateOnly(2026, 7, 22), preview.PeriodEnd);

        var metrics = preview.SourceRows.Where(x => x.IsCanonicalProductRow).Select(x => new ProductMetric(Guid.NewGuid(), x.ProductCode!, x.ProductName ?? "", x.RevenueOrdered, x.ProductViews, x.ProductClicks, x.OrdersPlaced));
        var result = KpiCalculator.Aggregate(metrics);
        Assert.Equal(272564346m, result.RevenueOrdered);
        Assert.Equal(770770, result.ProductViews);
        Assert.Equal(27948, result.ProductClicks);
        Assert.Equal(27948m / 770770m, result.Ctr);
        Assert.Equal(1948, result.OrdersPlaced);
        Assert.Equal(1948m / 27948m, result.OrderConversion);
    }

    [Fact]
    public async Task RealWorkbook_PersistsTransactionAndQueriesGoldenKpis()
    {
        var preview = await new ClosedXmlWorkbookAnalyzer().AnalyzeAsync(FindSample(), new());
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var factory = new TestFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        Guid shopId;
        await using (var db = factory.CreateDbContext())
        {
            await db.Database.EnsureCreatedAsync();
            var shop = new Shop { Name = "Golden" };
            db.Shops.Add(shop);
            await db.SaveChangesAsync();
            shopId = shop.Id;
        }

        var imported = await new ImportProcessor(factory, NullLogger<ImportProcessor>.Instance)
            .ImportAsync(shopId, preview, DuplicateImportAction.Skip, new(AutoIncludeNewProducts: true));
        var kpis = await new AnalyticsQueries(factory).GetKpisAsync(shopId, new(2026, 7, 22));

        Assert.Equal(117, imported.SnapshotsCreated);
        Assert.Equal(272564346m, kpis.RevenueOrdered);
        Assert.Equal(770770, kpis.ProductViews);
        Assert.Equal(27948, kpis.ProductClicks);
        Assert.Equal(1948, kpis.OrdersPlaced);
    }

    private static string FindSample()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "samples", "parentskudetail.20260722_20260722.xlsx");
            if (File.Exists(candidate)) return candidate;
            directory = directory.Parent;
        }
        throw new FileNotFoundException("Thiếu file golden sample.");
    }

    private sealed class TestFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    }
}
