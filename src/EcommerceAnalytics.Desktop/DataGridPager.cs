using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace EcommerceAnalytics.Desktop;

public sealed record PageSizeOption(string Label, int? Value);

public sealed class DataGridPager<T> : ObservableObject
{
    private IReadOnlyList<T> _items = [];
    private int _currentPage = 1;
    private PageSizeOption _selectedPageSize;

    public DataGridPager()
    {
        _selectedPageSize = PageSizeOptions[0];
        FirstPageCommand = new RelayCommand(GoToFirstPage, () => CanGoPrevious);
        PreviousPageCommand = new RelayCommand(GoToPreviousPage, () => CanGoPrevious);
        NextPageCommand = new RelayCommand(GoToNextPage, () => CanGoNext);
        LastPageCommand = new RelayCommand(GoToLastPage, () => CanGoNext);
    }

    public ObservableCollection<T> PagedItems { get; } = [];

    public IReadOnlyList<PageSizeOption> PageSizeOptions { get; } =
    [
        new("20 dòng/trang", 20),
        new("50 dòng/trang", 50),
        new("100 dòng/trang", 100),
        new("Tất cả", null)
    ];

    public IRelayCommand FirstPageCommand { get; }
    public IRelayCommand PreviousPageCommand { get; }
    public IRelayCommand NextPageCommand { get; }
    public IRelayCommand LastPageCommand { get; }

    public int CurrentPage => TotalPages == 0 ? 0 : _currentPage;
    public int TotalItems => _items.Count;
    public int TotalPages => TotalItems == 0 ? 0 : (int)Math.Ceiling((double)TotalItems / EffectivePageSize);
    public bool CanGoPrevious => TotalPages > 0 && _currentPage > 1;
    public bool CanGoNext => TotalPages > 0 && _currentPage < TotalPages;
    public string PageText => $"Trang {CurrentPage:N0} / {TotalPages:N0}";
    public string RangeText => TotalItems == 0
        ? "0 / 0 dòng"
        : $"Hiển thị {FirstVisibleItem:N0} - {LastVisibleItem:N0} trong {TotalItems:N0} dòng";

    public PageSizeOption SelectedPageSize
    {
        get => _selectedPageSize;
        set
        {
            if (value is null || !SetProperty(ref _selectedPageSize, value))
            {
                return;
            }

            _currentPage = 1;
            RefreshPage();
        }
    }

    private int EffectivePageSize => SelectedPageSize.Value ?? Math.Max(TotalItems, 1);
    private int FirstVisibleItem => ((_currentPage - 1) * EffectivePageSize) + 1;
    private int LastVisibleItem => Math.Min(_currentPage * EffectivePageSize, TotalItems);

    public void SetItems(IEnumerable<T> items, bool resetToFirstPage = true)
    {
        _items = items.ToList();
        _currentPage = resetToFirstPage ? 1 : Math.Clamp(_currentPage, 1, Math.Max(TotalPages, 1));
        RefreshPage();
    }

    private void GoToFirstPage()
    {
        _currentPage = 1;
        RefreshPage();
    }

    private void GoToPreviousPage()
    {
        _currentPage--;
        RefreshPage();
    }

    private void GoToNextPage()
    {
        _currentPage++;
        RefreshPage();
    }

    private void GoToLastPage()
    {
        _currentPage = TotalPages;
        RefreshPage();
    }

    private void RefreshPage()
    {
        _currentPage = Math.Clamp(_currentPage, 1, Math.Max(TotalPages, 1));
        PagedItems.Clear();

        foreach (var item in _items.Skip((_currentPage - 1) * EffectivePageSize).Take(EffectivePageSize))
        {
            PagedItems.Add(item);
        }

        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalItems));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(PageText));
        OnPropertyChanged(nameof(RangeText));
        FirstPageCommand.NotifyCanExecuteChanged();
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        LastPageCommand.NotifyCanExecuteChanged();
    }
}
