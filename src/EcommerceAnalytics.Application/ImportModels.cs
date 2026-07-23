using EcommerceAnalytics.Domain;

namespace EcommerceAnalytics.Application;

public sealed record ImportOptions(long MaximumFileBytes = 50 * 1024 * 1024, int MaximumRowsPerSheet = 200_000, bool AutoIncludeNewProducts = false);
public sealed record ImportProgress(int Percentage, string Message);
public sealed record SheetPreview(string Name, int RowCount, int ColumnCount, bool HasRequiredHeaders, int CanonicalRows, int VariantRows);

public sealed record ParsedRawRow(
    string SheetName,
    int RowNumber,
    string? ProductCode,
    string? ProductName,
    string? VariantCode,
    bool IsCanonicalProductRow,
    string RawColumnsJson,
    decimal? RevenueOrdered,
    long? ProductViews,
    long? ProductClicks,
    long? OrdersPlaced);

public sealed class WorkbookPreview
{
    public required string FilePath { get; init; }
    public required string FileName { get; init; }
    public required string FileHashSha256 { get; init; }
    public DateOnly? PeriodStart { get; set; }
    public DateOnly? PeriodEnd { get; set; }
    public bool RequiresDateSelection => PeriodStart is null || PeriodEnd is null;
    public required List<SheetPreview> Sheets { get; init; }
    public required List<ParsedRawRow> AllRows { get; init; }
    public required List<string> CandidateSourceSheets { get; init; }
    public required string SourceSheetName { get; set; }
    public List<string> Warnings { get; init; } = [];
    public int TotalRawRows => AllRows.Count;
    public IReadOnlyList<ParsedRawRow> SourceRows => AllRows.Where(x => x.SheetName == SourceSheetName).ToList();
    public int CanonicalRowCount => SourceRows.Count(x => x.IsCanonicalProductRow);
    public int VariantRowCount => SourceRows.Count(x => !x.IsCanonicalProductRow);
    public int UniqueProductCount => SourceRows.Where(x => !string.IsNullOrWhiteSpace(x.ProductCode)).Select(x => x.ProductCode).Distinct(StringComparer.Ordinal).Count();
}

public enum DuplicateImportAction { Skip, Replace }
public sealed record ImportResult(Guid? BatchId, bool WasSkipped, string Message, int ProductsCreated, int SnapshotsCreated);
public sealed record CalculationBatchResult(ImportBatch Batch, KpiResult Summary, IReadOnlyList<ProductMetric> Details);

public sealed record ProductCatalogImportResult(
    string SourceSheetName,
    int SourceRowCount,
    int ValidProductCount,
    int ProductsCreated,
    int ProductsUpdated,
    int ProductsUnchanged,
    int DuplicateRowsSkipped,
    int VariantRowsSkipped,
    int InvalidRowsSkipped);

public interface IWorkbookAnalyzer
{
    Task<WorkbookPreview> AnalyzeAsync(string filePath, ImportOptions options, IProgress<ImportProgress>? progress = null, CancellationToken cancellationToken = default);
}

public interface IImportProcessor
{
    Task<ImportResult> ImportAsync(Guid shopId, WorkbookPreview preview, DuplicateImportAction duplicateAction, ImportOptions options, IProgress<ImportProgress>? progress = null, CancellationToken cancellationToken = default);
}

public interface IProductCatalogImporter
{
    Task<ProductCatalogImportResult> ImportAsync(Guid shopId, string filePath, ImportOptions options, IProgress<ImportProgress>? progress = null, CancellationToken cancellationToken = default);
}

public interface IAnalyticsQueries
{
    Task<IReadOnlyList<Shop>> GetShopsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetProductsAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task SaveProductAsync(Product product, CancellationToken cancellationToken = default);
    Task SaveSettingsAsync(Guid shopId, bool autoIncludeNewProducts, CancellationToken cancellationToken = default);
    Task<KpiResult> GetKpisAsync(Guid shopId, DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductMetric>> GetProductMetricsAsync(Guid shopId, DateOnly date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ImportBatch>> GetImportHistoryAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<CalculationBatchResult?> GetLatestSuccessfulBatchAsync(Guid shopId, CancellationToken cancellationToken = default);
    Task<CalculationBatchResult?> GetBatchResultAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RawImportRow>> GetRawRowsAsync(Guid batchId, int maximumRows = 1000, CancellationToken cancellationToken = default);
    Task RollbackBatchAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ComparisonRule>> GetComparisonRulesAsync(CancellationToken cancellationToken = default);
    Task SaveComparisonRuleAsync(ComparisonRule rule, CancellationToken cancellationToken = default);
    Task DeleteComparisonRuleAsync(Guid ruleId, CancellationToken cancellationToken = default);
}

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task BackupAsync(CancellationToken cancellationToken = default);
}
