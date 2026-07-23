using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace EcommerceAnalytics.Desktop;

public sealed partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private async void SelectFile_OnClick(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Chọn báo cáo sản phẩm",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Excel Workbook") { Patterns = ["*.xlsx"] }]
        });
        if (files.Count == 1) await ((MainWindowViewModel)DataContext!).AnalyzeFileAsync(files[0].Path.LocalPath);
    }

    private async void ImportProductCatalog_OnClick(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Chọn file danh mục sản phẩm",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Excel Workbook") { Patterns = ["*.xlsx"] }]
        });
        if (files.Count == 1) await ((MainWindowViewModel)DataContext!).ImportProductCatalogAsync(files[0].Path.LocalPath);
    }

    private void ImportDropZone_OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private async void ImportDropZone_OnDrop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        var file = files?.FirstOrDefault();
        if (file is not null) await ((MainWindowViewModel)DataContext!).AnalyzeFileAsync(file.Path.LocalPath);
    }
}
