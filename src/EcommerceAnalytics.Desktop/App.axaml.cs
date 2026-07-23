using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;

namespace EcommerceAnalytics.Desktop;

public sealed partial class App : Avalonia.Application
{
    public static IServiceProvider Services { get; set; } = null!;
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = Services.GetRequiredService<MainWindow>();
            desktop.MainWindow = window;
            _ = ((MainWindowViewModel)window.DataContext!).InitializeAsync();
        }
        base.OnFrameworkInitializationCompleted();
    }
}
