using EcommerceAnalytics.Application;

namespace EcommerceAnalytics.Application.Tests;

public sealed class ToastServiceTests
{
    [Fact]
    public async Task SuccessToast_IsAddedOnlyAfterSaveCompletes()
    {
        var service = new ToastService();
        var saveCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var operation = service.NotifySuccessAfterAsync(() => saveCompletion.Task, "Đã lưu", "Thành công");
        Assert.Empty(service.Notifications);

        saveCompletion.SetResult();
        await operation;
        Assert.Equal(ToastKind.Success, Assert.Single(service.Notifications).Kind);
    }

    [Fact]
    public async Task FailedSave_DoesNotAddSuccessToast()
    {
        var service = new ToastService();
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.NotifySuccessAfterAsync(
            () => Task.FromException(new InvalidOperationException("save failed")),
            "Đã lưu",
            "Thành công"));

        Assert.DoesNotContain(service.Notifications, x => x.Kind == ToastKind.Success);
    }
}
