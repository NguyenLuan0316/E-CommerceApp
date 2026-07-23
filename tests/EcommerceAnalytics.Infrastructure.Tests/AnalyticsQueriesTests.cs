using EcommerceAnalytics.Domain;
using EcommerceAnalytics.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EcommerceAnalytics.Infrastructure.Tests;

public sealed class AnalyticsQueriesTests
{
    [Fact]
    public async Task ImportHistory_SortsDateTimeOffsetInDotNet_ForSqliteCompatibility()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var factory = new TestFactory(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        Guid shopId;

        await using (var db = factory.CreateDbContext())
        {
            await db.Database.EnsureCreatedAsync();
            var shop = new Shop { Name = "Test" };
            db.Shops.Add(shop);
            db.ImportBatches.AddRange(
                Batch(shop.Id, new DateTimeOffset(2026, 7, 21, 12, 0, 0, TimeSpan.FromHours(7))),
                Batch(shop.Id, new DateTimeOffset(2026, 7, 22, 8, 0, 0, TimeSpan.FromHours(7))));
            await db.SaveChangesAsync();
            shopId = shop.Id;
        }

        var history = await new AnalyticsQueries(factory).GetImportHistoryAsync(shopId);

        Assert.Equal(2, history.Count);
        Assert.True(history[0].ImportedAt > history[1].ImportedAt);
    }

    private static ImportBatch Batch(Guid shopId, DateTimeOffset importedAt) => new()
    {
        ShopId = shopId,
        FileName = $"sample-{importedAt:yyyyMMdd}.xlsx",
        FileHashSha256 = Guid.NewGuid().ToString("N").PadRight(64, '0'),
        PeriodStart = DateOnly.FromDateTime(importedAt.Date),
        PeriodEnd = DateOnly.FromDateTime(importedAt.Date),
        SourceSheetName = "Source",
        ImportedAt = importedAt,
        Status = ImportStatus.Completed
    };

    private sealed class TestFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    }
}
