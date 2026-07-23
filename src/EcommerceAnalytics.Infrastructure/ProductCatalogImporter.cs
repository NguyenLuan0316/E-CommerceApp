using ClosedXML.Excel;
using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace EcommerceAnalytics.Infrastructure;

public sealed class ProductCatalogImporter(
    IDbContextFactory<AppDbContext> factory,
    ILogger<ProductCatalogImporter> logger) : IProductCatalogImporter
{
    private const string PreferredSheet = "Sản Phẩm Hiệu Quả Tốt";
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public async Task<ProductCatalogImportResult> ImportAsync(
        Guid shopId,
        string filePath,
        ImportOptions options,
        IProgress<ImportProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (shopId == Guid.Empty) throw new ArgumentException("Cửa hàng không hợp lệ.", nameof(shopId));
        if (!string.Equals(Path.GetExtension(filePath), ".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Chỉ chấp nhận file .xlsx.");

        var info = new FileInfo(filePath);
        if (!info.Exists) throw new FileNotFoundException("Không tìm thấy file Excel.", filePath);
        if (info.Length > options.MaximumFileBytes)
            throw new InvalidDataException($"File vượt giới hạn {options.MaximumFileBytes:N0} byte.");

        progress?.Report(new(5, "Đang kiểm tra file danh mục sản phẩm..."));
        var parsed = await Task.Run(
            () => ParseWorkbook(filePath, options, progress, cancellationToken),
            cancellationToken);

        progress?.Report(new(65, "Đang đồng bộ danh mục sản phẩm..."));
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        if (!await db.Shops.AnyAsync(x => x.Id == shopId, cancellationToken))
            throw new InvalidOperationException("Không tìm thấy cửa hàng đích.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var existing = await db.Products
                .Where(x => x.ShopId == shopId)
                .ToDictionaryAsync(x => x.ExternalProductCode, StringComparer.Ordinal, cancellationToken);
            var created = 0;
            var updated = 0;
            var unchanged = 0;

            foreach (var item in parsed.Products)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!existing.TryGetValue(item.Code, out var product))
                {
                    product = new Product
                    {
                        ShopId = shopId,
                        ExternalProductCode = item.Code,
                        ImportedName = item.Name,
                        IsIncludedInCalculation = options.AutoIncludeNewProducts
                    };
                    existing.Add(item.Code, product);
                    db.Products.Add(product);
                    created++;
                }
                else if (!string.Equals(product.ImportedName, item.Name, StringComparison.Ordinal))
                {
                    product.ImportedName = item.Name;
                    product.UpdatedAt = DateTimeOffset.UtcNow;
                    updated++;
                }
                else
                {
                    unchanged++;
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            progress?.Report(new(100, "Đã nhập danh mục sản phẩm."));
            logger.LogInformation(
                "Imported product catalog from {FileName}, sheet {SheetName}: {Created} created, {Updated} updated, {Unchanged} unchanged",
                info.Name, parsed.SourceSheetName, created, updated, unchanged);

            return new(
                parsed.SourceSheetName,
                parsed.SourceRowCount,
                parsed.Products.Count,
                created,
                updated,
                unchanged,
                parsed.DuplicateRowsSkipped,
                parsed.VariantRowsSkipped,
                parsed.InvalidRowsSkipped);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogError(ex, "Product catalog import failed for {FileName}", info.Name);
            throw;
        }
    }

    private static ParsedCatalog ParseWorkbook(
        string filePath,
        ImportOptions options,
        IProgress<ImportProgress>? progress,
        CancellationToken cancellationToken)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920);
        using var workbook = new XLWorkbook(stream);
        var candidateNames = new List<string>();

        foreach (var worksheet in workbook.Worksheets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var used = worksheet.RangeUsed();
            if (used is null) continue;
            var headers = used.FirstRow().Cells().Select(CellText).ToList();
            var map = ExcelHeaders.Map(headers);
            if (map.ContainsKey(ExcelHeaders.ProductCode) && map.ContainsKey(ExcelHeaders.ProductName))
                candidateNames.Add(worksheet.Name);
        }

        if (candidateNames.Count == 0)
            throw new InvalidDataException("Không có sheet nào chứa đủ cột 'Mã sản phẩm' và 'Sản phẩm'.");

        var sourceName = candidateNames.FirstOrDefault(x => string.Equals(x, PreferredSheet, StringComparison.OrdinalIgnoreCase))
            ?? candidateNames[0];
        var source = workbook.Worksheet(sourceName);
        var range = source.RangeUsed()!;
        var sourceRowCount = range.RowCount() - 1;
        if (sourceRowCount > options.MaximumRowsPerSheet)
            throw new InvalidDataException($"Sheet '{sourceName}' vượt giới hạn {options.MaximumRowsPerSheet:N0} dòng.");

        var sourceHeaders = range.FirstRow().Cells().Select(CellText).ToList();
        var sourceMap = ExcelHeaders.Map(sourceHeaders);
        var codeColumn = sourceMap[ExcelHeaders.ProductCode] + 1;
        var nameColumn = sourceMap[ExcelHeaders.ProductName] + 1;
        var variantColumn = sourceMap.TryGetValue(ExcelHeaders.VariantCode, out var variantIndex) ? variantIndex + 1 : (int?)null;
        var products = new Dictionary<string, CatalogProduct>(StringComparer.Ordinal);
        var duplicateRows = 0;
        var variantRows = 0;
        var invalidRows = 0;
        var processedRows = 0;

        foreach (var row in range.RowsUsed().Skip(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            processedRows++;
            if (variantColumn is not null && ExcelValueParser.Identifier(CellText(row.Cell(variantColumn.Value))) is not null)
            {
                variantRows++;
                continue;
            }

            var code = ExcelValueParser.Identifier(CellText(row.Cell(codeColumn)));
            var name = CellText(row.Cell(nameColumn)).Trim();
            if (code is null || string.IsNullOrWhiteSpace(name))
            {
                invalidRows++;
                continue;
            }

            if (!products.TryAdd(code, new(code, name))) duplicateRows++;
            if (processedRows % 500 == 0)
                progress?.Report(new(10 + (processedRows * 50 / Math.Max(1, sourceRowCount)), $"Đã đọc {processedRows:N0}/{sourceRowCount:N0} dòng danh mục..."));
        }

        if (products.Count == 0)
            throw new InvalidDataException($"Sheet '{sourceName}' không có dòng sản phẩm hợp lệ.");

        progress?.Report(new(60, $"Đã đọc {products.Count:N0} sản phẩm hợp lệ từ sheet {sourceName}."));
        return new(sourceName, sourceRowCount, products.Values.ToList(), duplicateRows, variantRows, invalidRows);
    }

    private static string CellText(IXLCell cell) => cell.GetFormattedString(Vietnamese).Trim();

    private sealed record CatalogProduct(string Code, string Name);
    private sealed record ParsedCatalog(
        string SourceSheetName,
        int SourceRowCount,
        List<CatalogProduct> Products,
        int DuplicateRowsSkipped,
        int VariantRowsSkipped,
        int InvalidRowsSkipped);
}
