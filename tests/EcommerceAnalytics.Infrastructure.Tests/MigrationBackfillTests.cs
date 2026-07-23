using EcommerceAnalytics.Domain;
using EcommerceAnalytics.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EcommerceAnalytics.Infrastructure.Tests;

public sealed class MigrationBackfillTests
{
    [Fact]
    public async Task LegacyBatch_RemainsReadableAfterMigrationAndBackfill()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        var factory = new TestFactory(options);
        await using (var db = factory.CreateDbContext())
            await db.GetService<IMigrator>().MigrateAsync("20260722140822_InitialCreate");

        var shopId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var batchId = Guid.NewGuid();
        await InsertLegacyDataAsync(connection, shopId, productId, batchId);

        var tempRoot = Path.Combine(Path.GetTempPath(), "EcommerceAnalyticsTests", Guid.NewGuid().ToString("N"));
        var paths = new AppPaths(tempRoot, Path.Combine(tempRoot, "unused.db"), Path.Combine(tempRoot, "logs"), Path.Combine(tempRoot, "backups"));
        await new DatabaseInitializer(factory, paths).InitializeAsync();

        var result = await new AnalyticsQueries(factory).GetBatchResultAsync(batchId);
        Assert.NotNull(result);
        Assert.Equal(125m, result!.Summary.RevenueOrdered);
        Assert.Equal(10, result.Summary.ProductViews);
        Assert.Equal(1, result.Summary.SelectedProductCount);
        Assert.Equal("001", Assert.Single(result.Details).ProductCode);
    }

    private static async Task InsertLegacyDataAsync(SqliteConnection connection, Guid shopId, Guid productId, Guid batchId)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Shops (Id, Name, Marketplace, IsActive, CreatedAt, UpdatedAt)
            VALUES ($shop, 'Legacy', 'Shopee', 1, $now, $now);
            INSERT INTO Products (Id, ShopId, ExternalProductCode, ImportedName, DisplayNameOverride, IsIncludedInCalculation, IsArchived, Note, CreatedAt, UpdatedAt)
            VALUES ($product, $shop, '001', 'Legacy product', NULL, 1, 0, NULL, $now, $now);
            INSERT INTO ImportBatches (Id, ShopId, FileName, FileHashSha256, PeriodStart, PeriodEnd, SourceSheetName, ImportedAt, Status, TotalSheetCount, TotalRawRows, CanonicalRowCount, VariantRowCount, WarningCount, ErrorMessage)
            VALUES ($batch, $shop, 'legacy.xlsx', $hash, '2026-07-22', '2026-07-22', 'Source', $now, 1, 1, 1, 1, 0, 0, NULL);
            INSERT INTO ProductMetricSnapshots (ImportBatchId, ShopId, ProductId, ReportDate, RevenueOrdered, ProductViews, ProductClicks, OrdersPlaced, SourceSheetName, SourceRowNumber)
            VALUES ($batch, $shop, $product, '2026-07-22', '125', 10, 2, 1, 'Source', 2);
            """;
        command.Parameters.AddWithValue("$shop", shopId);
        command.Parameters.AddWithValue("$product", productId);
        command.Parameters.AddWithValue("$batch", batchId);
        command.Parameters.AddWithValue("$hash", new string('a', 64));
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class TestFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    }
}
