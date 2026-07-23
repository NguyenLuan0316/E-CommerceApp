using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using EcommerceAnalytics.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EcommerceAnalytics.Infrastructure.Tests;

public sealed class ImportProcessorTests
{
    [Fact]
    public async Task SameFileProcessedTwice_CreatesTwoIndependentCalculationBatches()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var preview = Preview("hash-one", [Row("001", 2)]);
        var processor = new ImportProcessor(fixture.Factory, NullLogger<ImportProcessor>.Instance);
        var first = await processor.ImportAsync(fixture.ShopId, preview, DuplicateImportAction.Skip, new(AutoIncludeNewProducts: true));
        var second = await processor.ImportAsync(fixture.ShopId, preview, DuplicateImportAction.Skip, new(AutoIncludeNewProducts: true));
        Assert.False(first.WasSkipped);
        Assert.False(second.WasSkipped);
        await using var db = await fixture.Factory.CreateDbContextAsync();
        Assert.Equal(2, await db.ImportBatches.CountAsync());
        Assert.Equal(2, await db.ProductMetricSnapshots.CountAsync());
        Assert.Equal(2, await db.BatchCalculationSummaries.CountAsync());
        Assert.Equal(2, await db.BatchProductCalculationDetails.CountAsync());
    }

    [Fact]
    public async Task DuplicateHash_WithReplace_IsProcessedAgainAndKeepsRawHistory()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var preview = Preview("hash-repeat", [Row("001", 2)]);
        var processor = new ImportProcessor(fixture.Factory, NullLogger<ImportProcessor>.Instance);

        var first = await processor.ImportAsync(fixture.ShopId, preview, DuplicateImportAction.Replace, new(AutoIncludeNewProducts: true));
        var second = await processor.ImportAsync(fixture.ShopId, preview, DuplicateImportAction.Replace, new(AutoIncludeNewProducts: true));

        Assert.False(first.WasSkipped);
        Assert.False(second.WasSkipped);
        await using var db = await fixture.Factory.CreateDbContextAsync();
        Assert.Equal(2, await db.ImportBatches.CountAsync());
        Assert.Equal(2, await db.RawImportRows.CountAsync());
        Assert.Equal(2, await db.ProductMetricSnapshots.CountAsync());
        Assert.Equal(2, await db.BatchCalculationSummaries.CountAsync());
        Assert.Equal(2, await db.BatchProductCalculationDetails.CountAsync());
        Assert.Equal(ImportStatus.Replaced, await db.ImportBatches.Where(x => x.Id == first.BatchId).Select(x => x.Status).SingleAsync());
        Assert.Equal(ImportStatus.Completed, await db.ImportBatches.Where(x => x.Id == second.BatchId).Select(x => x.Status).SingleAsync());
    }

    [Fact]
    public async Task ProductSelectionChangedAfterImport_DoesNotChangeFrozenBatchResult()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var processor = new ImportProcessor(fixture.Factory, NullLogger<ImportProcessor>.Instance);
        var result = await processor.ImportAsync(fixture.ShopId, Preview("frozen", [Row("001", 2)]), DuplicateImportAction.Replace, new(AutoIncludeNewProducts: true));
        var queries = new AnalyticsQueries(fixture.Factory);
        var before = await queries.GetBatchResultAsync(result.BatchId!.Value);

        await using (var db = await fixture.Factory.CreateDbContextAsync())
        {
            var product = await db.Products.SingleAsync();
            product.IsIncludedInCalculation = false;
            product.DisplayNameOverride = "Tên đã đổi";
            await db.SaveChangesAsync();
        }

        var after = await queries.GetBatchResultAsync(result.BatchId.Value);
        Assert.NotNull(before);
        Assert.NotNull(after);
        Assert.Equal(before!.Summary, after!.Summary);
        Assert.Equal("Product", Assert.Single(after.Details).ProductName);
        Assert.Equal(1, after.Summary.SelectedProductCount);
    }

    [Fact]
    public async Task LatestDashboardBatch_EqualsSameHistoryBatchSummary_AndUsesWeightedRates()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var processor = new ImportProcessor(fixture.Factory, NullLogger<ImportProcessor>.Instance);
        await processor.ImportAsync(fixture.ShopId, Preview("older", [Row("001", 2)]), DuplicateImportAction.Replace, new(AutoIncludeNewProducts: true));
        var latestImport = await processor.ImportAsync(fixture.ShopId, Preview("latest", [
            new ParsedRawRow("Source", 2, "001", "A", null, true, "{}", 100m, 10, 3, 1),
            new ParsedRawRow("Source", 3, "002", "B", null, true, "{}", 200m, 30, 5, 2)
        ]), DuplicateImportAction.Replace, new(AutoIncludeNewProducts: true));

        var queries = new AnalyticsQueries(fixture.Factory);
        var dashboard = await queries.GetLatestSuccessfulBatchAsync(fixture.ShopId);
        var history = await queries.GetBatchResultAsync(latestImport.BatchId!.Value);

        Assert.NotNull(dashboard);
        Assert.NotNull(history);
        Assert.Equal(latestImport.BatchId, dashboard!.Batch.Id);
        Assert.Equal(history!.Summary, dashboard.Summary);
        Assert.Equal(0.2m, dashboard.Summary.Ctr);
        Assert.Equal(0.375m, dashboard.Summary.OrderConversion);
    }

    [Fact]
    public async Task FailedImport_RollsBackWholeTransaction()
    {
        await using var fixture = await DatabaseFixture.CreateAsync();
        var preview = Preview("hash-bad", [Row("001", 2), Row("001", 3)]);
        var processor = new ImportProcessor(fixture.Factory, NullLogger<ImportProcessor>.Instance);
        await Assert.ThrowsAnyAsync<Exception>(() => processor.ImportAsync(fixture.ShopId, preview, DuplicateImportAction.Replace, new(AutoIncludeNewProducts: true)));
        await using var db = await fixture.Factory.CreateDbContextAsync();
        Assert.Empty(await db.ImportBatches.ToListAsync());
        Assert.Empty(await db.RawImportRows.ToListAsync());
        Assert.Empty(await db.ProductMetricSnapshots.ToListAsync());
    }

    private static ParsedRawRow Row(string code, int row) => new("Source", row, code, "Product", null, true, "{}", 10m, 5, 2, 1);

    private static WorkbookPreview Preview(string hash, List<ParsedRawRow> rows) => new()
    {
        FilePath = "sample.xlsx",
        FileName = "sample.20260722_20260722.xlsx",
        FileHashSha256 = hash,
        PeriodStart = new(2026, 7, 22),
        PeriodEnd = new(2026, 7, 22),
        Sheets = [new("Source", rows.Count, 9, true, rows.Count, 0)],
        AllRows = rows,
        CandidateSourceSheets = ["Source"],
        SourceSheetName = "Source"
    };

    private sealed class DatabaseFixture(SqliteConnection connection, TestFactory factory, Guid shopId) : IAsyncDisposable
    {
        public TestFactory Factory { get; } = factory;
        public Guid ShopId { get; } = shopId;
        public static async Task<DatabaseFixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
            var factory = new TestFactory(options);
            await using var db = await factory.CreateDbContextAsync();
            await db.Database.EnsureCreatedAsync();
            var shop = new Shop { Name = "Test" };
            db.Shops.Add(shop);
            await db.SaveChangesAsync();
            return new(connection, factory, shop.Id);
        }
        public async ValueTask DisposeAsync() => await connection.DisposeAsync();
    }

    private sealed class TestFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    }
}
