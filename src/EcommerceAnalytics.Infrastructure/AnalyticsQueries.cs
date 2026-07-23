using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using Microsoft.EntityFrameworkCore;

namespace EcommerceAnalytics.Infrastructure;

public sealed class AnalyticsQueries(IDbContextFactory<AppDbContext> factory) : IAnalyticsQueries
{
    public async Task<IReadOnlyList<Shop>> GetShopsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.Shops.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetProductsAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.Products.AsNoTracking().Where(x => x.ShopId == shopId).OrderBy(x => x.ExternalProductCode).ToListAsync(cancellationToken);
    }

    public async Task SaveProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var existing = await db.Products.SingleOrDefaultAsync(x => x.Id == product.Id, cancellationToken);
        if (existing is null)
        {
            if (await db.Products.AnyAsync(x => x.ShopId == product.ShopId && x.ExternalProductCode == product.ExternalProductCode, cancellationToken))
                throw new InvalidOperationException("Mã sản phẩm đã tồn tại trong cửa hàng.");
            product.UpdatedAt = DateTimeOffset.UtcNow;
            db.Products.Add(product);
        }
        else
        {
            existing.DisplayNameOverride = product.DisplayNameOverride;
            existing.Note = product.Note;
            existing.IsIncludedInCalculation = product.IsIncludedInCalculation;
            existing.IsArchived = product.IsArchived;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveSettingsAsync(Guid shopId, bool autoIncludeNewProducts, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var shop = await db.Shops.SingleAsync(x => x.Id == shopId, cancellationToken);
        shop.AutoIncludeNewProducts = autoIncludeNewProducts;
        shop.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<KpiResult> GetKpisAsync(Guid shopId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var result = await GetLatestBatchForDateAsync(shopId, date, cancellationToken);
        return result?.Summary ?? KpiCalculator.Aggregate([]);
    }

    public async Task<IReadOnlyList<ProductMetric>> GetProductMetricsAsync(Guid shopId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var result = await GetLatestBatchForDateAsync(shopId, date, cancellationToken);
        return result?.Details ?? [];
    }

    public async Task<IReadOnlyList<ImportBatch>> GetImportHistoryAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var batches = await db.ImportBatches.AsNoTracking().Include(x => x.CalculationSummary)
            .Where(x => x.ShopId == shopId)
            .ToListAsync(cancellationToken);

        return batches.OrderByDescending(x => x.ImportedAt).ToList();
    }

    public async Task<CalculationBatchResult?> GetLatestSuccessfulBatchAsync(Guid shopId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var candidates = await db.ImportBatches.AsNoTracking()
            .Where(x => x.ShopId == shopId && (x.Status == ImportStatus.Completed || x.Status == ImportStatus.Replaced))
            .Select(x => new { x.Id, x.ImportedAt })
            .ToListAsync(cancellationToken);
        var batchId = candidates.OrderByDescending(x => x.ImportedAt).Select(x => (Guid?)x.Id).FirstOrDefault();
        return batchId is null ? null : await GetBatchResultAsync(batchId.Value, cancellationToken);
    }

    public async Task<CalculationBatchResult?> GetBatchResultAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var batch = await db.ImportBatches.AsNoTracking().Include(x => x.CalculationSummary).SingleOrDefaultAsync(x => x.Id == batchId, cancellationToken);
        if (batch?.CalculationSummary is null) return null;
        var details = await db.BatchProductCalculationDetails.AsNoTracking()
            .Where(x => x.ImportBatchId == batchId)
            .OrderBy(x => x.ProductCode)
            .Select(x => new ProductMetric(x.ProductId, x.ProductCode, x.ProductName, x.RevenueOrdered, x.ProductViews, x.ProductClicks, x.OrdersPlaced, x.HasData))
            .ToListAsync(cancellationToken);
        var stored = batch.CalculationSummary;
        var summary = new KpiResult(
            stored.RevenueOrdered,
            stored.ProductViews,
            stored.ProductClicks,
            stored.ProductViews == 0 ? null : (decimal)stored.ProductClicks / stored.ProductViews,
            stored.OrdersPlaced,
            stored.ProductClicks == 0 ? null : (decimal)stored.OrdersPlaced / stored.ProductClicks,
            stored.SelectedProductCount,
            stored.ProductWithDataCount,
            stored.MissingProductCount);
        return new CalculationBatchResult(batch, summary, details);
    }

    private async Task<CalculationBatchResult?> GetLatestBatchForDateAsync(Guid shopId, DateOnly date, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var candidates = await db.ImportBatches.AsNoTracking()
            .Where(x => x.ShopId == shopId && x.PeriodEnd == date && (x.Status == ImportStatus.Completed || x.Status == ImportStatus.Replaced))
            .Select(x => new { x.Id, x.ImportedAt })
            .ToListAsync(cancellationToken);
        var batchId = candidates.OrderByDescending(x => x.ImportedAt).Select(x => (Guid?)x.Id).FirstOrDefault();
        return batchId is null ? null : await GetBatchResultAsync(batchId.Value, cancellationToken);
    }

    public async Task<IReadOnlyList<RawImportRow>> GetRawRowsAsync(Guid batchId, int maximumRows = 1000, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.RawImportRows.AsNoTracking().Where(x => x.ImportBatchId == batchId).OrderBy(x => x.SheetName).ThenBy(x => x.RowNumber).Take(maximumRows).ToListAsync(cancellationToken);
    }

    public async Task RollbackBatchAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var batch = await db.ImportBatches.SingleAsync(x => x.Id == batchId, cancellationToken);
        batch.Status = ImportStatus.RolledBack;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ComparisonRule>> GetComparisonRulesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.ComparisonRules.AsNoTracking().OrderByDescending(x => x.Priority).ToListAsync(cancellationToken);
    }

    public async Task SaveComparisonRuleAsync(ComparisonRule rule, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var existing = await db.ComparisonRules.SingleOrDefaultAsync(x => x.Id == rule.Id, cancellationToken);
        if (existing is null) db.ComparisonRules.Add(rule);
        else
        {
            existing.Name = rule.Name; existing.IsEnabled = rule.IsEnabled; existing.RuleType = rule.RuleType;
            existing.DayOfMonth = rule.DayOfMonth; existing.ExactMonth = rule.ExactMonth; existing.ExactDay = rule.ExactDay;
            existing.ComparisonMode = rule.ComparisonMode; existing.Priority = rule.Priority; existing.UpdatedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteComparisonRuleAsync(Guid ruleId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.ComparisonRules.Where(x => x.Id == ruleId).ExecuteDeleteAsync(cancellationToken);
    }
}
