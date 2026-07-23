using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EcommerceAnalytics.Infrastructure;

public sealed class ImportProcessor(IDbContextFactory<AppDbContext> factory, ILogger<ImportProcessor> logger) : IImportProcessor
{
    public async Task<ImportResult> ImportAsync(Guid shopId, WorkbookPreview preview, DuplicateImportAction duplicateAction, ImportOptions options, IProgress<ImportProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        if (preview.PeriodStart is null || preview.PeriodEnd is null) throw new InvalidOperationException("Cần chọn ngày bắt đầu và kết thúc trước khi xử lý.");
        if (!preview.CandidateSourceSheets.Contains(preview.SourceSheetName, StringComparer.Ordinal)) throw new InvalidOperationException("Sheet nguồn không hợp lệ.");
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var batch = new ImportBatch
        {
            ShopId = shopId,
            FileName = preview.FileName,
            FileHashSha256 = preview.FileHashSha256,
            PeriodStart = preview.PeriodStart.Value,
            PeriodEnd = preview.PeriodEnd.Value,
            SourceSheetName = preview.SourceSheetName,
            Status = ImportStatus.Processing,
            TotalSheetCount = preview.Sheets.Count,
            TotalRawRows = preview.TotalRawRows,
            CanonicalRowCount = preview.CanonicalRowCount,
            VariantRowCount = preview.VariantRowCount,
            WarningCount = preview.Warnings.Count
        };
        try
        {
            progress?.Report(new(5, "Đang chuẩn bị transaction..."));
            var activeSamePeriod = await db.ImportBatches
                .Where(x => x.ShopId == shopId && x.PeriodStart == batch.PeriodStart && x.PeriodEnd == batch.PeriodEnd && x.Status == ImportStatus.Completed)
                .ToListAsync(cancellationToken);
            foreach (var old in activeSamePeriod) old.Status = ImportStatus.Replaced;

            db.ImportBatches.Add(batch);
            await db.SaveChangesAsync(cancellationToken);
            progress?.Report(new(15, "Đang lưu dữ liệu gốc của tất cả sheet..."));
            db.RawImportRows.AddRange(preview.AllRows.Select(row => new RawImportRow
            {
                ImportBatchId = batch.Id,
                SheetName = row.SheetName,
                RowNumber = row.RowNumber,
                ProductCode = row.ProductCode,
                VariantCode = row.VariantCode,
                IsCanonicalProductRow = row.SheetName == preview.SourceSheetName && row.IsCanonicalProductRow,
                RawColumnsJson = row.RawColumnsJson
            }));

            var canonicalRows = preview.SourceRows.Where(x => x.IsCanonicalProductRow && !string.IsNullOrWhiteSpace(x.ProductCode)).ToList();
            var existing = await db.Products.Where(x => x.ShopId == shopId).ToDictionaryAsync(x => x.ExternalProductCode, StringComparer.Ordinal, cancellationToken);
            var created = 0;
            var snapshots = 0;
            foreach (var row in canonicalRows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!existing.TryGetValue(row.ProductCode!, out var product))
                {
                    product = new Product
                    {
                        ShopId = shopId,
                        ExternalProductCode = row.ProductCode!,
                        ImportedName = row.ProductName ?? row.ProductCode!,
                        IsIncludedInCalculation = options.AutoIncludeNewProducts
                    };
                    existing.Add(product.ExternalProductCode, product);
                    db.Products.Add(product);
                    created++;
                }
                else
                {
                    product.ImportedName = row.ProductName ?? product.ImportedName;
                    product.UpdatedAt = DateTimeOffset.UtcNow;
                }

                db.ProductMetricSnapshots.Add(new ProductMetricSnapshot
                {
                    ImportBatchId = batch.Id,
                    ShopId = shopId,
                    Product = product,
                    ReportDate = batch.PeriodEnd,
                    RevenueOrdered = row.RevenueOrdered,
                    ProductViews = row.ProductViews,
                    ProductClicks = row.ProductClicks,
                    OrdersPlaced = row.OrdersPlaced,
                    SourceSheetName = row.SheetName,
                    SourceRowNumber = row.RowNumber
                });
                snapshots++;
            }

            await db.SaveChangesAsync(cancellationToken);

            // Freeze the exact selected catalog and its metrics at processing time. Historical
            // calculation results must never depend on later edits to Product flags or names.
            var selectedProducts = existing.Values
                .Where(x => x.IsIncludedInCalculation && !x.IsArchived)
                .OrderBy(x => x.ExternalProductCode, StringComparer.Ordinal)
                .ToList();
            var sourceByCode = canonicalRows
                .GroupBy(x => x.ProductCode!, StringComparer.Ordinal)
                .ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
            var frozenMetrics = new List<ProductMetric>(selectedProducts.Count);
            foreach (var product in selectedProducts)
            {
                var hasData = sourceByCode.TryGetValue(product.ExternalProductCode, out var source);
                var detail = new BatchProductCalculationDetail
                {
                    ImportBatchId = batch.Id,
                    ProductId = product.Id,
                    ProductCode = product.ExternalProductCode,
                    ProductName = product.DisplayName,
                    RevenueOrdered = hasData ? source!.RevenueOrdered : null,
                    ProductViews = hasData ? source!.ProductViews : null,
                    ProductClicks = hasData ? source!.ProductClicks : null,
                    OrdersPlaced = hasData ? source!.OrdersPlaced : null,
                    HasData = hasData
                };
                db.BatchProductCalculationDetails.Add(detail);
                frozenMetrics.Add(new ProductMetric(detail.ProductId, detail.ProductCode, detail.ProductName, detail.RevenueOrdered, detail.ProductViews, detail.ProductClicks, detail.OrdersPlaced, detail.HasData));
            }

            var summary = KpiCalculator.Aggregate(frozenMetrics);
            db.BatchCalculationSummaries.Add(new BatchCalculationSummary
            {
                ImportBatchId = batch.Id,
                RevenueOrdered = summary.RevenueOrdered,
                ProductViews = summary.ProductViews,
                ProductClicks = summary.ProductClicks,
                OrdersPlaced = summary.OrdersPlaced,
                SelectedProductCount = summary.SelectedProductCount,
                ProductWithDataCount = summary.ProductWithDataCount,
                MissingProductCount = summary.MissingProductCount
            });

            progress?.Report(new(80, "Đang đồng bộ sản phẩm và KPI..."));
            batch.Status = ImportStatus.Completed;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            progress?.Report(new(100, "Nhập dữ liệu thành công."));
            logger.LogInformation("Imported batch {ImportBatchId} from {FileName}, sheet {SheetName}: {SnapshotCount} snapshots", batch.Id, batch.FileName, batch.SourceSheetName, snapshots);
            return new(batch.Id, false, "Nhập dữ liệu thành công.", created, snapshots);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogError(ex, "Import failed for batch {ImportBatchId}, file {FileName}, sheet {SheetName}", batch.Id, batch.FileName, batch.SourceSheetName);
            throw;
        }
    }
}
