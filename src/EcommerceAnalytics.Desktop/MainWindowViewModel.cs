using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EcommerceAnalytics.Application;
using EcommerceAnalytics.Domain;
using EcommerceAnalytics.Infrastructure;
using System.Collections.ObjectModel;
using System.Globalization;

namespace EcommerceAnalytics.Desktop;

public sealed partial class MainWindowViewModel(
    IWorkbookAnalyzer analyzer,
    IImportProcessor importProcessor,
    IProductCatalogImporter productCatalogImporter,
    IAnalyticsQueries queries,
    AppPaths paths) : ObservableObject
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private Guid _shopId;
    private WorkbookPreview? _preview;
    private CancellationTokenSource? _importCancellation;
    private List<ProductRowViewModel> _allProducts = [];
    private List<MetricRowViewModel> _allMetrics = [];

    [ObservableProperty] private string _currentPage = "Tổng quan";
    [ObservableProperty] private string _statusMessage = "Sẵn sàng";
    [ObservableProperty] private string _selectedShopName = "Đang tải...";
    [ObservableProperty] private DateTimeOffset? _selectedDate = DateTimeOffset.Now;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private double _importProgress;
    [ObservableProperty] private string _importProgressText = "0%";
    [ObservableProperty] private string _importFeedbackTitle = "Chưa chọn file";
    [ObservableProperty] private string _importFeedbackMessage = "Chọn hoặc kéo thả một file .xlsx để bắt đầu.";
    [ObservableProperty] private bool _hasImportFeedback;
    [ObservableProperty] private bool _isImportOperationRunning;
    [ObservableProperty] private string _revenueText = "0 VND";
    [ObservableProperty] private string _viewsText = "0";
    [ObservableProperty] private string _clicksText = "0";
    [ObservableProperty] private string _ctrText = "—";
    [ObservableProperty] private string _ordersText = "0";
    [ObservableProperty] private string _conversionText = "—";
    [ObservableProperty] private string _productCoverageText = "0 sản phẩm";
    [ObservableProperty] private string _metricSearchText = string.Empty;
    [ObservableProperty] private string _productSearchText = string.Empty;
    [ObservableProperty] private string _selectedProductFilter = "Tất cả";
    [ObservableProperty] private string _productListSummary = "0 sản phẩm";
    [ObservableProperty] private string _newProductCode = string.Empty;
    [ObservableProperty] private string _newProductName = string.Empty;
    [ObservableProperty] private string _previewFileName = string.Empty;
    [ObservableProperty] private DateTimeOffset? _previewStartDate;
    [ObservableProperty] private DateTimeOffset? _previewEndDate;
    [ObservableProperty] private string? _selectedSourceSheet;
    [ObservableProperty] private string _previewStats = string.Empty;
    [ObservableProperty] private string _previewWarnings = string.Empty;
    [ObservableProperty] private bool _autoIncludeNewProducts;
    [ObservableProperty] private DateTimeOffset? _comparisonCurrentDate = DateTimeOffset.Now;
    [ObservableProperty] private DateTimeOffset? _comparisonPreviousDate = DateTimeOffset.Now.AddDays(-1);
    [ObservableProperty] private string _comparisonRuleText = "Chọn ngày để hệ thống đề xuất quy tắc so sánh.";
    [ObservableProperty] private ComparisonRuleRowViewModel? _selectedComparisonRule;
    [ObservableProperty] private string _newRuleName = string.Empty;
    [ObservableProperty] private string _newRuleType = nameof(ComparisonRuleType.DayOfMonth);
    [ObservableProperty] private string _newRuleMode = nameof(ComparisonMode.SameDayPreviousMonth);
    [ObservableProperty] private int? _newRuleDay;
    [ObservableProperty] private int? _newRuleMonth;
    [ObservableProperty] private HistoryRowViewModel? _selectedHistory;
    [ObservableProperty] private HistoryRowViewModel? _selectedDashboardBatch;
    [ObservableProperty] private bool _confirmRollback;
    [ObservableProperty] private bool _isRawDataVisible;
    [ObservableProperty] private string _dashboardBatchContext = "Chưa có batch xử lý thành công.";
    [ObservableProperty] private string _historyBatchContext = "Chọn một lần xử lý để xem kết quả đã đóng băng.";
    [ObservableProperty] private string _historyRevenueText = "0 VND";
    [ObservableProperty] private string _historyViewsText = "0";
    [ObservableProperty] private string _historyClicksText = "0";
    [ObservableProperty] private string _historyCtrText = "—";
    [ObservableProperty] private string _historyOrdersText = "0";
    [ObservableProperty] private string _historyConversionText = "—";
    [ObservableProperty] private string _historyProductCoverageText = "0 sản phẩm";

    public DataGridPager<MetricRowViewModel> MetricsPager { get; } = new();
    public DataGridPager<ProductRowViewModel> ProductsPager { get; } = new();
    public DataGridPager<HistoryRowViewModel> HistoryPager { get; } = new();
    public DataGridPager<MetricRowViewModel> HistoryMetricsPager { get; } = new();
    public DataGridPager<RawRowViewModel> RawRowsPager { get; } = new();
    public ObservableCollection<MetricRowViewModel> FilteredMetrics => MetricsPager.PagedItems;
    public ObservableCollection<ProductRowViewModel> FilteredProducts => ProductsPager.PagedItems;
    public ObservableCollection<HistoryRowViewModel> History => HistoryPager.PagedItems;
    public ObservableCollection<HistoryRowViewModel> DashboardBatches { get; } = [];
    public ObservableCollection<MetricRowViewModel> HistoryMetrics => HistoryMetricsPager.PagedItems;
    public ObservableCollection<RawRowViewModel> RawRows => RawRowsPager.PagedItems;
    public ToastService ToastService { get; } = new();
    public ObservableCollection<ToastNotification> Toasts => ToastService.Notifications;
    public ObservableCollection<ComparisonRowViewModel> ComparisonRows { get; } = [];
    public ObservableCollection<ComparisonRuleRowViewModel> ComparisonRules { get; } = [];
    public ObservableCollection<string> CandidateSheets { get; } = [];
    public IReadOnlyList<string> ProductFilters { get; } = ["Tất cả", "Đang được tính", "Không được tính", "Đã lưu trữ"];
    public IReadOnlyList<string> ComparisonRuleTypes { get; } = Enum.GetNames<ComparisonRuleType>();
    public IReadOnlyList<string> ComparisonModes { get; } = Enum.GetNames<ComparisonMode>();
    public string ApplicationDataPath => paths.RootDirectory;
    public bool HasPreview => _preview is not null;
    public bool CanProcessImport => HasPreview && !IsBusy;
    public string ImportActionText => IsImportOperationRunning ? "Đang xử lý..." : "Xử lý dữ liệu";
    public bool HasProducts => ProductsPager.TotalItems > 0;
    public bool IsProductListEmpty => !HasProducts;
    public bool IsDashboard => CurrentPage == "Tổng quan";
    public bool IsImport => CurrentPage == "Nhập dữ liệu";
    public bool IsProducts => CurrentPage == "Sản phẩm";
    public bool IsComparison => CurrentPage == "So sánh";
    public bool IsHistory => CurrentPage == "Lịch sử";
    public bool IsSettings => CurrentPage == "Cài đặt";

    public async Task InitializeAsync()
    {
        try
        {
            var shops = await queries.GetShopsAsync();
            var shop = shops.First();
            _shopId = shop.Id;
            SelectedShopName = shop.Name;
            AutoIncludeNewProducts = shop.AutoIncludeNewProducts;
            await RefreshAsync();
        }
        catch (Exception ex) { ShowError(ex); }
    }

    [RelayCommand]
    private async Task NavigateAsync(string? page)
    {
        if (string.IsNullOrWhiteSpace(page)) return;
        CurrentPage = page;
        NotifyPageProperties();
        if (IsProducts) await LoadProductsAsync();
        else if (IsHistory) await LoadHistoryAsync();
        else if (IsDashboard) await LoadDashboardAsync();
        else if (IsComparison) { await LoadComparisonRulesAsync(); await SuggestComparisonDateAsync(); }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (_shopId == Guid.Empty) return;
        IsBusy = true;
        try
        {
            await Task.WhenAll(LoadDashboardAsync(), LoadProductsAsync(), LoadHistoryAsync());
            StatusMessage = "Dữ liệu đã được làm mới";
        }
        catch (Exception ex) { ShowError(ex); }
        finally { IsBusy = false; }
    }

    public async Task AnalyzeFileAsync(string filePath)
    {
        IsBusy = true;
        IsImportOperationRunning = true;
        ImportProgress = 0;
        ImportProgressText = "0%";
        HasImportFeedback = true;
        ImportFeedbackTitle = "Đang phân tích file";
        ImportFeedbackMessage = Path.GetFileName(filePath);
        _importCancellation = new CancellationTokenSource();
        try
        {
            var progress = CreateImportProgress("Đang phân tích file");
            _preview = await analyzer.AnalyzeAsync(filePath, new(), progress, _importCancellation.Token);
            await Task.Yield();
            PreviewFileName = _preview.FileName;
            PreviewStartDate = ToOffset(_preview.PeriodStart);
            PreviewEndDate = ToOffset(_preview.PeriodEnd);
            CandidateSheets.Clear();
            foreach (var sheet in _preview.CandidateSourceSheets) CandidateSheets.Add(sheet);
            SelectedSourceSheet = _preview.SourceSheetName;
            PreviewWarnings = _preview.Warnings.Count == 0 ? "Không có cảnh báo." : string.Join(Environment.NewLine, _preview.Warnings);
            UpdatePreviewStats();
            StatusMessage = "Đã phân tích file, chưa ghi database";
            ImportProgress = 100;
            ImportProgressText = "100%";
            ImportFeedbackTitle = "File đã sẵn sàng để xử lý";
            ImportFeedbackMessage = $"Đã đọc {_preview.TotalRawRows:N0} dòng, nhận diện {_preview.CanonicalRowCount:N0} sản phẩm cha từ sheet '{_preview.SourceSheetName}'. Kiểm tra thông tin bên dưới rồi bấm Xử lý dữ liệu.";
            OnPropertyChanged(nameof(HasPreview));
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Đã hủy phân tích file";
            ImportFeedbackTitle = "Đã hủy phân tích";
            ImportFeedbackMessage = "File chưa được ghi vào database.";
        }
        catch (Exception ex)
        {
            ImportFeedbackTitle = "Không thể đọc file";
            ImportFeedbackMessage = ex.Message;
            ShowError(ex);
        }
        finally
        {
            IsImportOperationRunning = false;
            IsBusy = false;
            OnPropertyChanged(nameof(CanProcessImport));
        }
    }

    [RelayCommand]
    private async Task ProcessImportAsync()
    {
        if (_preview is null)
        {
            HasImportFeedback = true;
            ImportFeedbackTitle = "Chưa có file để xử lý";
            ImportFeedbackMessage = "Vui lòng chọn hoặc kéo thả file Excel trước.";
            return;
        }
        if (PreviewStartDate is null || PreviewEndDate is null)
        {
            StatusMessage = "Vui lòng chọn đủ ngày báo cáo.";
            HasImportFeedback = true;
            ImportFeedbackTitle = "Thiếu ngày báo cáo";
            ImportFeedbackMessage = "Chọn đủ ngày bắt đầu và ngày kết thúc trước khi xử lý dữ liệu.";
            return;
        }
        _preview.PeriodStart = DateOnly.FromDateTime(PreviewStartDate.Value.Date);
        _preview.PeriodEnd = DateOnly.FromDateTime(PreviewEndDate.Value.Date);
        _preview.SourceSheetName = SelectedSourceSheet ?? _preview.SourceSheetName;
        IsBusy = true;
        IsImportOperationRunning = true;
        ImportProgress = 0;
        ImportProgressText = "0%";
        HasImportFeedback = true;
        ImportFeedbackTitle = "Đang xử lý dữ liệu";
        ImportFeedbackMessage = $"Đang nhập '{_preview.FileName}' vào database. Không đóng ứng dụng trong lúc xử lý.";
        _importCancellation = new CancellationTokenSource();
        try
        {
            var progress = CreateImportProgress("Đang xử lý dữ liệu");
            var result = await importProcessor.ImportAsync(_shopId, _preview, DuplicateImportAction.Replace, new(AutoIncludeNewProducts: AutoIncludeNewProducts), progress, _importCancellation.Token);
            await Task.Yield();
            StatusMessage = result.Message;
            ImportProgress = 100;
            ImportProgressText = "100%";
            SelectedDate = PreviewEndDate;
            SelectedDashboardBatch = null;
            await Task.WhenAll(LoadDashboardAsync(), LoadProductsAsync(), LoadHistoryAsync());
            ImportFeedbackTitle = "Xử lý dữ liệu thành công";
            ImportFeedbackMessage = $"Đã xử lý {result.SnapshotsCreated:N0} sản phẩm cho ngày {PreviewEndDate:dd/MM/yyyy}. Lần xử lý này đã được lưu trong lịch sử và dữ liệu KPI cùng kỳ đã được cập nhật.";
            ShowToast("Xử lý dữ liệu thành công", "Batch mới đã được lưu độc lập cùng KPI và chi tiết tính toán.", ToastKind.Success);
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Đã hủy import; transaction đã rollback.";
            ImportFeedbackTitle = "Đã hủy import";
            ImportFeedbackMessage = "Không có dữ liệu dở dang được ghi vào database.";
        }
        catch (Exception ex)
        {
            ImportFeedbackTitle = "Import không thành công";
            ImportFeedbackMessage = ex.Message;
            ShowError(ex);
        }
        finally
        {
            IsImportOperationRunning = false;
            IsBusy = false;
            OnPropertyChanged(nameof(CanProcessImport));
        }
    }

    [RelayCommand] private void CancelImport() => _importCancellation?.Cancel();

    private Progress<ImportProgress> CreateImportProgress(string title) => new(p =>
    {
        ImportProgress = p.Percentage;
        ImportProgressText = $"{p.Percentage}%";
        ImportFeedbackTitle = title;
        ImportFeedbackMessage = p.Message;
        StatusMessage = p.Message;
    });

    private async Task LoadDashboardAsync()
    {
        CalculationBatchResult? result = null;
        if (SelectedDashboardBatch is not null)
            result = await queries.GetBatchResultAsync(SelectedDashboardBatch.BatchId);
        result ??= await queries.GetLatestSuccessfulBatchAsync(_shopId);
        ApplyDashboardResult(result);
    }

    private void ApplyDashboardResult(CalculationBatchResult? result)
    {
        var kpis = result?.Summary ?? KpiCalculator.Aggregate([]);
        var metrics = result?.Details ?? [];
        RevenueText = VietnameseMetricFormatter.Money(kpis.RevenueOrdered);
        ViewsText = VietnameseMetricFormatter.Count(kpis.ProductViews);
        ClicksText = VietnameseMetricFormatter.Count(kpis.ProductClicks);
        CtrText = VietnameseMetricFormatter.Percent(kpis.Ctr);
        OrdersText = VietnameseMetricFormatter.Count(kpis.OrdersPlaced);
        ConversionText = VietnameseMetricFormatter.Percent(kpis.OrderConversion);
        ProductCoverageText = $"{kpis.SelectedProductCount:N0} đã chọn • {kpis.ProductWithDataCount:N0} có dữ liệu • {kpis.MissingProductCount:N0} thiếu";
        _allMetrics = metrics.Select(MetricRowViewModel.From).ToList();
        ApplyMetricFilter();
        if (result is null)
        {
            DashboardBatchContext = "Chưa có batch xử lý thành công.";
            return;
        }
        DashboardBatchContext = BatchContext(result.Batch);
        var matching = DashboardBatches.FirstOrDefault(x => x.BatchId == result.Batch.Id);
        if (matching is not null && SelectedDashboardBatch?.BatchId != matching.BatchId) SelectedDashboardBatch = matching;
    }

    private async Task LoadProductsAsync(bool preservePendingChanges = false)
    {
        var pendingByCode = preservePendingChanges
            ? _allProducts.ToDictionary(x => x.ExternalProductCode, StringComparer.Ordinal)
            : null;
        _allProducts = (await queries.GetProductsAsync(_shopId)).Select(ProductRowViewModel.From).ToList();
        if (pendingByCode is not null)
        {
            foreach (var product in _allProducts)
            {
                if (!pendingByCode.TryGetValue(product.ExternalProductCode, out var pending)) continue;
                product.DisplayNameOverride = pending.DisplayNameOverride;
                product.Note = pending.Note;
                product.IsIncludedInCalculation = pending.IsIncludedInCalculation;
                product.IsArchived = pending.IsArchived;
            }
        }
        ApplyProductFilter();
    }

    private async Task LoadHistoryAsync()
    {
        var dashboardId = SelectedDashboardBatch?.BatchId;
        var historyId = SelectedHistory?.BatchId;
        var history = new List<HistoryRowViewModel>();
        DashboardBatches.Clear();
        foreach (var batch in await queries.GetImportHistoryAsync(_shopId))
        {
            var row = HistoryRowViewModel.From(batch);
            history.Add(row);
            if (batch.CalculationSummary is not null && (batch.Status == ImportStatus.Completed || batch.Status == ImportStatus.Replaced)) DashboardBatches.Add(row);
        }
        HistoryPager.SetItems(history);
        SelectedDashboardBatch = DashboardBatches.FirstOrDefault(x => x.BatchId == dashboardId) ?? DashboardBatches.FirstOrDefault();
        SelectedHistory = history.FirstOrDefault(x => x.BatchId == historyId) ?? history.FirstOrDefault();
    }

    [RelayCommand]
    private async Task SaveProductsAsync()
    {
        try
        {
            IsBusy = true;
            await ToastService.NotifySuccessAfterAsync(async () =>
            {
                foreach (var row in _allProducts) await queries.SaveProductAsync(row.ToDomain(_shopId));
                await LoadDashboardAsync();
            }, "Đã lưu sản phẩm", "Lựa chọn tính toán và thông tin sản phẩm đã được cập nhật.");
            StatusMessage = "Đã lưu cấu hình sản phẩm";
        }
        catch (Exception ex) { ShowError(ex); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task AddProductAsync()
    {
        if (string.IsNullOrWhiteSpace(NewProductCode) || string.IsNullOrWhiteSpace(NewProductName))
        {
            StatusMessage = "Cần nhập mã và tên sản phẩm.";
            return;
        }
        try
        {
            var savedCode = NewProductCode.Trim();
            await queries.SaveProductAsync(new Product { ShopId = _shopId, ExternalProductCode = savedCode, ImportedName = NewProductName.Trim() });
            NewProductCode = string.Empty;
            NewProductName = string.Empty;
            await LoadProductsAsync(preservePendingChanges: true);
            StatusMessage = "Đã thêm sản phẩm; mặc định chưa dùng để tính toán.";
            ShowToast("Đã thêm sản phẩm", $"Sản phẩm {savedCode} đã được lưu.", ToastKind.Success);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    public async Task ImportProductCatalogAsync(string filePath)
    {
        if (IsBusy || _shopId == Guid.Empty) return;
        IsBusy = true;
        ImportProgress = 0;
        _importCancellation = new CancellationTokenSource();
        try
        {
            var progress = new Progress<ImportProgress>(p => { ImportProgress = p.Percentage; StatusMessage = p.Message; });
            var result = await productCatalogImporter.ImportAsync(
                _shopId,
                filePath,
                new(AutoIncludeNewProducts: AutoIncludeNewProducts),
                progress,
                _importCancellation.Token);
            await LoadProductsAsync(preservePendingChanges: true);
            await LoadDashboardAsync();
            var skipped = result.DuplicateRowsSkipped + result.VariantRowsSkipped + result.InvalidRowsSkipped;
            StatusMessage = $"Đã đọc {result.ValidProductCount:N0} sản phẩm từ '{result.SourceSheetName}': thêm {result.ProductsCreated:N0}, cập nhật {result.ProductsUpdated:N0}, giữ nguyên {result.ProductsUnchanged:N0}, bỏ qua {skipped:N0} dòng.";
            ShowToast("Đã lưu danh mục", $"Thêm {result.ProductsCreated:N0}, cập nhật {result.ProductsUpdated:N0} sản phẩm.", ToastKind.Success);
        }
        catch (OperationCanceledException) { StatusMessage = "Đã hủy import danh mục; transaction đã rollback."; }
        catch (Exception ex) { ShowError(ex); }
        finally
        {
            IsBusy = false;
            ImportProgress = 0;
        }
    }

    [RelayCommand] private void SelectAllProducts() { foreach (var item in FilteredProducts) item.IsIncludedInCalculation = true; }
    [RelayCommand] private void DeselectAllProducts() { foreach (var item in FilteredProducts) item.IsIncludedInCalculation = false; }

    [RelayCommand]
    private async Task ViewRawRowsAsync()
    {
        RawRowsPager.SetItems([]);
        if (SelectedHistory is null) return;
        var rows = await queries.GetRawRowsAsync(SelectedHistory.BatchId);
        RawRowsPager.SetItems(rows.Select(RawRowViewModel.From));
        IsRawDataVisible = true;
        StatusMessage = $"Đang hiển thị {RawRowsPager.TotalItems:N0} dòng raw đầu tiên; JSON giữ toàn bộ header-value.";
    }

    [RelayCommand]
    private void HideRawRows()
    {
        IsRawDataVisible = false;
        RawRowsPager.SetItems([]);
    }

    [RelayCommand]
    private async Task RollbackBatchAsync()
    {
        if (SelectedHistory is null || !ConfirmRollback)
        {
            StatusMessage = "Chọn batch và xác nhận trước khi rollback.";
            return;
        }
        try
        {
            await queries.RollbackBatchAsync(SelectedHistory.BatchId);
            ConfirmRollback = false;
            await LoadHistoryAsync();
            await LoadDashboardAsync();
            StatusMessage = "Đã rollback batch; batch ngày khác không bị ảnh hưởng.";
            ShowToast("Đã rollback batch", "Batch không còn được dùng cho KPI mặc định; raw history vẫn được giữ.", ToastKind.Success);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    [RelayCommand]
    private async Task CompareAsync()
    {
        if (ComparisonCurrentDate is null || ComparisonPreviousDate is null) return;
        try
        {
            var currentDate = DateOnly.FromDateTime(ComparisonCurrentDate.Value.Date);
            var previousDate = DateOnly.FromDateTime(ComparisonPreviousDate.Value.Date);
            var current = await queries.GetProductMetricsAsync(_shopId, currentDate);
            var previous = await queries.GetProductMetricsAsync(_shopId, previousDate);
            var currentById = current.ToDictionary(x => x.ProductId);
            var previousById = previous.ToDictionary(x => x.ProductId);
            var intersection = currentById.Keys.Intersect(previousById.Keys).Where(id => currentById[id].HasData && previousById[id].HasData).ToList();
            if (intersection.Count == 0)
            {
                ComparisonRows.Clear();
                StatusMessage = $"Chưa có dữ liệu giao nhau ngày {previousDate:dd/MM/yyyy}";
                return;
            }
            var a = KpiCalculator.Aggregate(intersection.Select(id => currentById[id]));
            var b = KpiCalculator.Aggregate(intersection.Select(id => previousById[id]));
            ComparisonRows.Clear();
            AddComparison("Doanh số", a.RevenueOrdered, b.RevenueOrdered, false, true);
            AddComparison("Lượt xem", a.ProductViews, b.ProductViews);
            AddComparison("Lượt nhấp", a.ProductClicks, b.ProductClicks);
            AddComparison("CTR", a.Ctr, b.Ctr, true);
            AddComparison("Đơn hàng", a.OrdersPlaced, b.OrdersPlaced);
            AddComparison("Tỷ lệ chuyển đổi", a.OrderConversion, b.OrderConversion, true);
            StatusMessage = $"So sánh trên {intersection.Count:N0} sản phẩm có dữ liệu ở cả hai ngày";
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private async Task SuggestComparisonDateAsync()
    {
        var current = DateOnly.FromDateTime((ComparisonCurrentDate ?? SelectedDate ?? DateTimeOffset.Now).Date);
        ComparisonCurrentDate = ToOffset(current);
        var suggestion = ComparisonDateResolver.Resolve(current, await queries.GetComparisonRulesAsync());
        ComparisonPreviousDate = ToOffset(suggestion.Date);
        ComparisonRuleText = suggestion.Rule is null ? "Quy tắc mặc định: ngày liền trước" : $"Đề xuất theo quy tắc: {suggestion.Rule.Name}";
    }

    private async Task LoadComparisonRulesAsync()
    {
        ComparisonRules.Clear();
        foreach (var rule in await queries.GetComparisonRulesAsync()) ComparisonRules.Add(ComparisonRuleRowViewModel.From(rule));
    }

    [RelayCommand]
    private async Task AddComparisonRuleAsync()
    {
        if (string.IsNullOrWhiteSpace(NewRuleName) || !Enum.TryParse<ComparisonRuleType>(NewRuleType, out var type) || !Enum.TryParse<ComparisonMode>(NewRuleMode, out var mode))
        {
            StatusMessage = "Thông tin rule chưa hợp lệ.";
            return;
        }
        try
        {
            var rule = new ComparisonRule { Name = NewRuleName.Trim(), RuleType = type, ComparisonMode = mode, DayOfMonth = NewRuleDay, ExactDay = NewRuleDay, ExactMonth = NewRuleMonth, Priority = 100 };
            await queries.SaveComparisonRuleAsync(rule);
            NewRuleName = string.Empty;
            await LoadComparisonRulesAsync();
            StatusMessage = "Đã thêm quy tắc so sánh.";
            ShowToast("Đã lưu quy tắc", "Quy tắc so sánh mới đã được thêm.", ToastKind.Success);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    [RelayCommand]
    private async Task SaveComparisonRulesAsync()
    {
        try
        {
            foreach (var row in ComparisonRules) await queries.SaveComparisonRuleAsync(row.ToDomain());
            StatusMessage = "Đã lưu các quy tắc so sánh.";
            await SuggestComparisonDateAsync();
            ShowToast("Đã lưu quy tắc", "Tất cả quy tắc so sánh đã được cập nhật.", ToastKind.Success);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    [RelayCommand]
    private async Task DeleteComparisonRuleAsync()
    {
        if (SelectedComparisonRule is null) return;
        try
        {
            await queries.DeleteComparisonRuleAsync(SelectedComparisonRule.Id);
            await LoadComparisonRulesAsync();
            StatusMessage = "Đã xóa quy tắc so sánh.";
            ShowToast("Đã xóa quy tắc", "Quy tắc so sánh đã được xóa.", ToastKind.Success);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        try
        {
            await queries.SaveSettingsAsync(_shopId, AutoIncludeNewProducts);
            StatusMessage = "Đã lưu cài đặt.";
            ShowToast("Đã lưu cài đặt", "Tùy chọn sản phẩm mới đã được cập nhật.", ToastKind.Success);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private async Task LoadHistoryBatchAsync(Guid batchId)
    {
        try
        {
            var result = await queries.GetBatchResultAsync(batchId);
            HistoryMetricsPager.SetItems([]);
            if (result is null)
            {
                HistoryBatchContext = "Batch này chưa có dữ liệu tính toán để hiển thị.";
                SetHistoryKpis(KpiCalculator.Aggregate([]));
                return;
            }
            HistoryBatchContext = BatchContext(result.Batch);
            SetHistoryKpis(result.Summary);
            HistoryMetricsPager.SetItems(result.Details.Select(MetricRowViewModel.From));
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void SetHistoryKpis(KpiResult kpis)
    {
        HistoryRevenueText = VietnameseMetricFormatter.Money(kpis.RevenueOrdered);
        HistoryViewsText = VietnameseMetricFormatter.Count(kpis.ProductViews);
        HistoryClicksText = VietnameseMetricFormatter.Count(kpis.ProductClicks);
        HistoryCtrText = VietnameseMetricFormatter.Percent(kpis.Ctr);
        HistoryOrdersText = VietnameseMetricFormatter.Count(kpis.OrdersPlaced);
        HistoryConversionText = VietnameseMetricFormatter.Percent(kpis.OrderConversion);
        HistoryProductCoverageText = $"{kpis.SelectedProductCount:N0} được tính • {kpis.ProductWithDataCount:N0} có dữ liệu • {kpis.MissingProductCount:N0} thiếu";
    }

    private static string BatchContext(ImportBatch batch)
        => $"{batch.FileName} • kỳ {batch.PeriodStart:dd/MM/yyyy}–{batch.PeriodEnd:dd/MM/yyyy} • xử lý {batch.ImportedAt.ToLocalTime():dd/MM/yyyy HH:mm:ss}";

    private void AddComparison(string name, decimal? current, decimal? previous, bool percentage = false, bool money = false)
    {
        var change = MetricChange.Create(current, previous);
        string Format(decimal? value) => value is null ? "N/A" : money ? VietnameseMetricFormatter.Money(value.Value) : percentage ? VietnameseMetricFormatter.Percent(value) : value.Value.ToString("N0", Vi);
        var difference = change.Difference is null ? "N/A" : percentage ? $"{change.Difference.Value * 100m:+0.00;-0.00;0.00} điểm %" : Format(change.Difference);
        var changeText = change.IsNew ? "Mới" : change.PercentChange is null ? "N/A" : change.PercentChange.Value.ToString("P2", Vi);
        ComparisonRows.Add(new(name, Format(current), Format(previous), difference, changeText));
    }

    private void ApplyMetricFilter()
    {
        var search = MetricSearchText.Trim();
        var filtered = _allMetrics.Where(x =>
            search.Length == 0 ||
            x.ProductCode.Contains(search, StringComparison.OrdinalIgnoreCase) ||
            x.ProductName.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        MetricsPager.SetItems(filtered);
    }

    private void ApplyProductFilter()
    {
        var search = ProductSearchText.Trim();
        var filtered = _allProducts.Where(x => search.Length == 0 || x.ExternalProductCode.Contains(search, StringComparison.OrdinalIgnoreCase) || x.ImportedName.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        filtered = SelectedProductFilter switch
        {
            "Đang được tính" => filtered.Where(x => x.IsIncludedInCalculation && !x.IsArchived),
            "Không được tính" => filtered.Where(x => !x.IsIncludedInCalculation && !x.IsArchived),
            "Đã lưu trữ" => filtered.Where(x => x.IsArchived),
            _ => filtered
        };
        ProductsPager.SetItems(filtered);
        ProductListSummary = $"{ProductsPager.TotalItems:N0} / {_allProducts.Count:N0} sản phẩm";
        OnPropertyChanged(nameof(HasProducts));
        OnPropertyChanged(nameof(IsProductListEmpty));
    }

    private void UpdatePreviewStats()
    {
        if (_preview is null) return;
        if (!string.IsNullOrWhiteSpace(SelectedSourceSheet)) _preview.SourceSheetName = SelectedSourceSheet;
        PreviewStats = $"{_preview.Sheets.Count} sheet • {_preview.TotalRawRows:N0} dòng gốc • {_preview.CanonicalRowCount:N0} dòng tổng • {_preview.VariantRowCount:N0} dòng phân loại • {_preview.UniqueProductCount:N0} mã sản phẩm";
    }

    partial void OnCurrentPageChanged(string value) => NotifyPageProperties();
    partial void OnIsImportOperationRunningChanged(bool value) => OnPropertyChanged(nameof(ImportActionText));
    partial void OnMetricSearchTextChanged(string value) => ApplyMetricFilter();
    partial void OnProductSearchTextChanged(string value) => ApplyProductFilter();
    partial void OnSelectedProductFilterChanged(string value) => ApplyProductFilter();
    partial void OnSelectedSourceSheetChanged(string? value) => UpdatePreviewStats();
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(CanProcessImport));
    partial void OnSelectedDashboardBatchChanged(HistoryRowViewModel? value) { if (_shopId != Guid.Empty && value is not null) _ = LoadDashboardAsync(); }
    partial void OnSelectedHistoryChanged(HistoryRowViewModel? value)
    {
        IsRawDataVisible = false;
        RawRowsPager.SetItems([]);
        if (_shopId != Guid.Empty && value is not null) _ = LoadHistoryBatchAsync(value.BatchId);
    }
    partial void OnComparisonCurrentDateChanged(DateTimeOffset? value) { if (_shopId != Guid.Empty) _ = SuggestComparisonDateAsync(); }

    private void NotifyPageProperties()
    {
        OnPropertyChanged(nameof(IsDashboard)); OnPropertyChanged(nameof(IsImport)); OnPropertyChanged(nameof(IsProducts));
        OnPropertyChanged(nameof(IsComparison)); OnPropertyChanged(nameof(IsHistory)); OnPropertyChanged(nameof(IsSettings));
    }

    private void ShowError(Exception ex)
    {
        var code = $"ERR-{DateTime.Now:HHmmss}";
        StatusMessage = $"Không thể hoàn tất thao tác ({code}). Vui lòng xem log để biết chi tiết.";
        ShowToast("Thao tác không thành công", $"{ex.Message} ({code})", ToastKind.Error);
        Serilog.Log.Error(ex, "UI operation failed with {ErrorCode}", code);
    }

    private void ShowToast(string title, string message, ToastKind kind)
        => ToastService.Show(title, message, kind);

    [RelayCommand]
    private void DismissToast(ToastNotification? toast)
    {
        if (toast is not null) ToastService.Dismiss(toast);
    }

    private static DateTimeOffset? ToOffset(DateOnly? date) => date is null ? null : new DateTimeOffset(date.Value.ToDateTime(TimeOnly.MinValue));
}

public sealed partial class ProductRowViewModel : ObservableObject
{
    public Guid Id { get; init; }
    public required string ExternalProductCode { get; init; }
    public required string ImportedName { get; init; }
    [ObservableProperty] private string? _displayNameOverride;
    [ObservableProperty] private string? _note;
    [ObservableProperty] private bool _isIncludedInCalculation;
    [ObservableProperty] private bool _isArchived;
    public static ProductRowViewModel From(Product value) => new() { Id = value.Id, ExternalProductCode = value.ExternalProductCode, ImportedName = value.ImportedName, DisplayNameOverride = value.DisplayNameOverride, Note = value.Note, IsIncludedInCalculation = value.IsIncludedInCalculation, IsArchived = value.IsArchived };
    public Product ToDomain(Guid shopId) => new() { Id = Id, ShopId = shopId, ExternalProductCode = ExternalProductCode, ImportedName = ImportedName, DisplayNameOverride = DisplayNameOverride, Note = Note, IsIncludedInCalculation = IsIncludedInCalculation, IsArchived = IsArchived };
}

public sealed record MetricRowViewModel(string ProductCode, string ProductName, string RevenueText, string ViewsText, string ClicksText, string CtrText, string OrdersText, string ConversionText, string DataStatus)
{
    public static MetricRowViewModel From(ProductMetric value)
    {
        if (!value.HasData) return new(value.ProductCode, value.ProductName, "N/A", "N/A", "N/A", "N/A", "N/A", "N/A", "Thiếu dữ liệu");
        var ctr = value.ProductViews is > 0 ? (decimal?)value.ProductClicks.GetValueOrDefault() / value.ProductViews.Value : null;
        var conversion = value.ProductClicks is > 0 ? (decimal?)value.OrdersPlaced.GetValueOrDefault() / value.ProductClicks.Value : null;
        return new(value.ProductCode, value.ProductName, VietnameseMetricFormatter.Money(value.RevenueOrdered ?? 0), VietnameseMetricFormatter.Count(value.ProductViews ?? 0), VietnameseMetricFormatter.Count(value.ProductClicks ?? 0), VietnameseMetricFormatter.Percent(ctr), VietnameseMetricFormatter.Count(value.OrdersPlaced ?? 0), VietnameseMetricFormatter.Percent(conversion), "Có dữ liệu");
    }
}

public sealed record HistoryRowViewModel(Guid BatchId, string FileName, string ShortHash, string Period, string ImportedAt, string SourceSheet, int ProductCount, string RevenueText, string ViewsText, string OrdersText, string CtrText, int WarningCount, string Status)
{
    public string DisplayLabel => $"{FileName} • {Period} • {ImportedAt}";
    public static HistoryRowViewModel From(ImportBatch value)
    {
        var summary = value.CalculationSummary;
        var ctr = summary is null || summary.ProductViews == 0 ? null : (decimal?)summary.ProductClicks / summary.ProductViews;
        return new(
            value.Id,
            value.FileName,
            value.FileHashSha256[..Math.Min(10, value.FileHashSha256.Length)],
            value.PeriodStart == value.PeriodEnd ? value.PeriodStart.ToString("dd/MM/yyyy", Vi) : $"{value.PeriodStart:dd/MM/yyyy}–{value.PeriodEnd:dd/MM/yyyy}",
            value.ImportedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss", Vi),
            value.SourceSheetName,
            summary?.SelectedProductCount ?? value.CanonicalRowCount,
            summary is null ? "—" : VietnameseMetricFormatter.Money(summary.RevenueOrdered),
            summary is null ? "—" : VietnameseMetricFormatter.Count(summary.ProductViews),
            summary is null ? "—" : VietnameseMetricFormatter.Count(summary.OrdersPlaced),
            VietnameseMetricFormatter.Percent(ctr),
            value.WarningCount,
            value.Status.ToString());
    }
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
}

public sealed record ComparisonRowViewModel(string Name, string Current, string Previous, string Difference, string Change);

public sealed partial class ComparisonRuleRowViewModel : ObservableObject
{
    public Guid Id { get; init; }
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private bool _isEnabled;
    public ComparisonRuleType RuleType { get; init; }
    [ObservableProperty] private int? _dayOfMonth;
    public int? ExactMonth { get; init; }
    public int? ExactDay { get; init; }
    public ComparisonMode ComparisonMode { get; init; }
    [ObservableProperty] private int _priority;
    public static ComparisonRuleRowViewModel From(ComparisonRule rule) => new() { Id = rule.Id, Name = rule.Name, IsEnabled = rule.IsEnabled, RuleType = rule.RuleType, DayOfMonth = rule.DayOfMonth, ExactMonth = rule.ExactMonth, ExactDay = rule.ExactDay, ComparisonMode = rule.ComparisonMode, Priority = rule.Priority };
    public ComparisonRule ToDomain() => new() { Id = Id, Name = Name, IsEnabled = IsEnabled, RuleType = RuleType, DayOfMonth = DayOfMonth, ExactMonth = ExactMonth, ExactDay = ExactDay, ComparisonMode = ComparisonMode, Priority = Priority };
}

public sealed record RawRowViewModel(string SheetName, int RowNumber, string? ProductCode, string? VariantCode, bool IsCanonical, string RawColumnsJson)
{
    public static RawRowViewModel From(RawImportRow row) => new(row.SheetName, row.RowNumber, row.ProductCode, row.VariantCode, row.IsCanonicalProductRow, row.RawColumnsJson);
}
