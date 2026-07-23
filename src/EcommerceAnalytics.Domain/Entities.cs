namespace EcommerceAnalytics.Domain;

public enum ImportStatus { Processing, Completed, Failed, Replaced, RolledBack }
public enum ComparisonRuleType { DefaultPreviousDay, DayOfMonth, DoubleDate, ExactDate }
public enum ComparisonMode { PreviousDay, SameDayPreviousMonth }

public sealed class Shop
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Marketplace { get; set; } = "Shopee";
    public bool IsActive { get; set; } = true;
    public bool AutoIncludeNewProducts { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<Product> Products { get; set; } = [];
}

public sealed class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShopId { get; set; }
    public Shop? Shop { get; set; }
    public string ExternalProductCode { get; set; } = string.Empty;
    public string ImportedName { get; set; } = string.Empty;
    public string? DisplayNameOverride { get; set; }
    public string DisplayName => string.IsNullOrWhiteSpace(DisplayNameOverride) ? ImportedName : DisplayNameOverride;
    public bool IsIncludedInCalculation { get; set; }
    public bool IsArchived { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ProductMetricSnapshot> Snapshots { get; set; } = [];
}

public sealed class ImportBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShopId { get; set; }
    public Shop? Shop { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileHashSha256 { get; set; } = string.Empty;
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public string SourceSheetName { get; set; } = string.Empty;
    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;
    public ImportStatus Status { get; set; } = ImportStatus.Processing;
    public int TotalSheetCount { get; set; }
    public long TotalRawRows { get; set; }
    public int CanonicalRowCount { get; set; }
    public int VariantRowCount { get; set; }
    public int WarningCount { get; set; }
    public string? ErrorMessage { get; set; }
    public List<RawImportRow> RawRows { get; set; } = [];
    public List<ProductMetricSnapshot> Snapshots { get; set; } = [];
    public BatchCalculationSummary? CalculationSummary { get; set; }
    public List<BatchProductCalculationDetail> CalculationDetails { get; set; } = [];
}

public sealed class BatchCalculationSummary
{
    public Guid ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }
    public decimal RevenueOrdered { get; set; }
    public long ProductViews { get; set; }
    public long ProductClicks { get; set; }
    public long OrdersPlaced { get; set; }
    public int SelectedProductCount { get; set; }
    public int ProductWithDataCount { get; set; }
    public int MissingProductCount { get; set; }
}

public sealed class BatchProductCalculationDetail
{
    public long Id { get; set; }
    public Guid ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal? RevenueOrdered { get; set; }
    public long? ProductViews { get; set; }
    public long? ProductClicks { get; set; }
    public long? OrdersPlaced { get; set; }
    public bool HasData { get; set; }
}

public sealed class RawImportRow
{
    public long Id { get; set; }
    public Guid ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }
    public string SheetName { get; set; } = string.Empty;
    public int RowNumber { get; set; }
    public string? ProductCode { get; set; }
    public string? VariantCode { get; set; }
    public bool IsCanonicalProductRow { get; set; }
    public string RawColumnsJson { get; set; } = "{}";
}

public sealed class ProductMetricSnapshot
{
    public long Id { get; set; }
    public Guid ImportBatchId { get; set; }
    public ImportBatch? ImportBatch { get; set; }
    public Guid ShopId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public DateOnly ReportDate { get; set; }
    public decimal? RevenueOrdered { get; set; }
    public long? ProductViews { get; set; }
    public long? ProductClicks { get; set; }
    public long? OrdersPlaced { get; set; }
    public string SourceSheetName { get; set; } = string.Empty;
    public int SourceRowNumber { get; set; }
}

public sealed class ComparisonRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public ComparisonRuleType RuleType { get; set; }
    public int? DayOfMonth { get; set; }
    public int? ExactMonth { get; set; }
    public int? ExactDay { get; set; }
    public ComparisonMode ComparisonMode { get; set; }
    public int Priority { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
