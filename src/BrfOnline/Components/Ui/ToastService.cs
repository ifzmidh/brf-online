namespace BrfOnline.Components.Ui;

public enum ToastVariant
{
    Default,
    Success,
    Warning,
    Destructive
}

public sealed record ToastMessage(
    Guid Id,
    string Title,
    string? Description = null,
    ToastVariant Variant = ToastVariant.Default,
    DateTimeOffset CreatedAt = default);

public sealed class ToastService
{
    private readonly List<ToastMessage> _toasts = [];

    public IReadOnlyList<ToastMessage> Toasts => _toasts;

    public event Action? OnChange;

    public void Show(string title, string? description = null, ToastVariant variant = ToastVariant.Default, int durationMs = 4500)
    {
        var toast = new ToastMessage(Guid.NewGuid(), title, description, variant, DateTimeOffset.UtcNow);
        _toasts.Add(toast);
        OnChange?.Invoke();

        if (durationMs > 0)
        {
            _ = AutoDismissAsync(toast.Id, durationMs);
        }
    }

    public void Success(string title, string? description = null)
        => Show(title, description, ToastVariant.Success);

    public void Error(string title, string? description = null)
        => Show(title, description, ToastVariant.Destructive, 6000);

    public void Dismiss(Guid id)
    {
        var removed = _toasts.RemoveAll(t => t.Id == id);
        if (removed > 0)
        {
            OnChange?.Invoke();
        }
    }

    private async Task AutoDismissAsync(Guid id, int durationMs)
    {
        await Task.Delay(durationMs);
        Dismiss(id);
    }
}
