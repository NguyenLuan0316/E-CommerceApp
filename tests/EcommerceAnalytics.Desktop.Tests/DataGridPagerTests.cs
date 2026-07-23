using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using EcommerceAnalytics.Infrastructure;

namespace EcommerceAnalytics.Desktop.Tests;

public sealed class DataGridPagerTests
{
    [Fact]
    public void NavigationAndPageSize_SliceItemsAndRecalculatePages()
    {
        var pager = new DataGridPager<int>();
        pager.SetItems(Enumerable.Range(1, 45));

        Assert.Equal(3, pager.TotalPages);
        Assert.Equal(Enumerable.Range(1, 20), pager.PagedItems);

        pager.NextPageCommand.Execute(null);

        Assert.Equal(2, pager.CurrentPage);
        Assert.Equal(Enumerable.Range(21, 20), pager.PagedItems);

        pager.SelectedPageSize = pager.PageSizeOptions.Single(x => x.Value == 50);

        Assert.Equal(1, pager.CurrentPage);
        Assert.Equal(45, pager.PagedItems.Count);
        Assert.Equal("Hiển thị 1 - 45 trong 45 dòng", pager.RangeText);
    }

    [Fact]
    public async Task ProductFilter_ResetsPaginationToFirstPage()
    {
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync();
        viewModel.ProductsPager.NextPageCommand.Execute(null);
        Assert.Equal(2, viewModel.ProductsPager.CurrentPage);

        viewModel.ProductSearchText = "Sản phẩm";

        Assert.Equal(1, viewModel.ProductsPager.CurrentPage);
        Assert.Equal(20, viewModel.FilteredProducts.Count);
    }

    [Fact]
    public async Task SelectAllProducts_ChangesOnlyCurrentFilteredPage()
    {
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync();

        viewModel.SelectAllProductsCommand.Execute(null);

        Assert.All(viewModel.FilteredProducts, product => Assert.True(product.IsIncludedInCalculation));
        viewModel.ProductsPager.NextPageCommand.Execute(null);
        Assert.Equal(20, viewModel.FilteredProducts.Count);
        Assert.All(viewModel.FilteredProducts, product => Assert.False(product.IsIncludedInCalculation));
    }

    private static MainWindowViewModel CreateViewModel()
    {
        var paths = new AppPaths("test", "test.db", "logs", "backups");
        return new(
            new StubWorkbookAnalyzer(),
            new StubImportProcessor(),
            new StubProductCatalogImporter(),
            new StubAnalyticsQueries(),
            paths);
    }

    private sealed class StubWorkbookAnalyzer : IWorkbookAnalyzer
    {
        public Task<WorkbookPreview> AnalyzeAsync(
            string filePath,
            ImportOptions options,
            IProgress<ImportProgress>? progress = null,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubImportProcessor : IImportProcessor
    {
        public Task<ImportResult> ImportAsync(
            Guid shopId,
            WorkbookPreview preview,
            DuplicateImportAction duplicateAction,
            ImportOptions options,
            IProgress<ImportProgress>? progress = null,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubProductCatalogImporter : IProductCatalogImporter
    {
        public Task<ProductCatalogImportResult> ImportAsync(
            Guid shopId,
            string filePath,
            ImportOptions options,
            IProgress<ImportProgress>? progress = null,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class StubAnalyticsQueries : IAnalyticsQueries
    {
        private readonly Shop _shop = new()
        {
            Id = Guid.NewGuid(),
            Name = "Test"
        };

        public Task<IReadOnlyList<Shop>> GetShopsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Shop>>([_shop]);

        public Task<IReadOnlyList<Product>> GetProductsAsync(
            Guid shopId,
            CancellationToken cancellationToken = default)
        {
            var products = Enumerable.Range(1, 45)
                .Select(index => new Product
                {
                    Id = Guid.NewGuid(),
                    ShopId = shopId,
                    ExternalProductCode = index.ToString("D3"),
                    ImportedName = $"Sản phẩm {index:D3}"
                })
                .ToList();
            return Task.FromResult<IReadOnlyList<Product>>(products);
        }

        public Task SaveProductAsync(
            Product product,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SaveSettingsAsync(
            Guid shopId,
            bool autoIncludeNewProducts,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<KpiResult> GetKpisAsync(
            Guid shopId,
            DateOnly date,
            CancellationToken cancellationToken = default)
            => Task.FromResult(KpiCalculator.Aggregate([]));

        public Task<IReadOnlyList<ProductMetric>> GetProductMetricsAsync(
            Guid shopId,
            DateOnly date,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ProductMetric>>([]);

        public Task<IReadOnlyList<ImportBatch>> GetImportHistoryAsync(
            Guid shopId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ImportBatch>>([]);

        public Task<CalculationBatchResult?> GetLatestSuccessfulBatchAsync(
            Guid shopId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<CalculationBatchResult?>(null);

        public Task<CalculationBatchResult?> GetBatchResultAsync(
            Guid batchId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<CalculationBatchResult?>(null);

        public Task<IReadOnlyList<RawImportRow>> GetRawRowsAsync(
            Guid batchId,
            int maximumRows = 1000,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RawImportRow>>([]);

        public Task RollbackBatchAsync(
            Guid batchId,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<IReadOnlyList<ComparisonRule>> GetComparisonRulesAsync(
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ComparisonRule>>([]);

        public Task SaveComparisonRuleAsync(
            ComparisonRule rule,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task DeleteComparisonRuleAsync(
            Guid ruleId,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
