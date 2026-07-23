using System.Collections.ObjectModel;

namespace EcommerceAnalytics.Application;

public enum ToastKind { Success, Error }

public sealed record ToastNotification(Guid Id, string Title, string Message, ToastKind Kind, string AccentColor, string Icon)
{
    public static ToastNotification Create(string title, string message, ToastKind kind) => new(
        Guid.NewGuid(),
        title,
        message,
        kind,
        kind == ToastKind.Success ? "#34D399" : "#FB7185",
        kind == ToastKind.Success ? "✓" : "!");
}

public sealed class ToastService
{
    public ObservableCollection<ToastNotification> Notifications { get; } = [];

    public async Task NotifySuccessAfterAsync(Func<Task> operation, string title, string message)
    {
        await operation();
        Show(title, message, ToastKind.Success);
    }

    public void Show(string title, string message, ToastKind kind)
    {
        while (Notifications.Count >= 4) Notifications.RemoveAt(0);
        var toast = ToastNotification.Create(title, message, kind);
        Notifications.Add(toast);
        _ = AutoDismissAsync(toast, kind == ToastKind.Success ? TimeSpan.FromSeconds(4) : TimeSpan.FromSeconds(6));
    }

    public void Dismiss(ToastNotification toast) => Notifications.Remove(toast);

    private async Task AutoDismissAsync(ToastNotification toast, TimeSpan delay)
    {
        await Task.Delay(delay);
        Notifications.Remove(toast);
    }
}
