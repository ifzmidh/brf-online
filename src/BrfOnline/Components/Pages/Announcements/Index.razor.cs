using BrfOnline.Auth;
using BrfOnline.Components.UI;
using BrfOnline.Dtos;

namespace BrfOnline.Components.Pages.Announcements;

public partial class Index
{
    private readonly AnnouncementQuery _query = new() { PageSize = 10 };
    private PagedResult<AnnouncementDto>? _result;
    private string? _categoryFilter;
    private string? _publishFilter;
    private bool _canManage;
    private bool _loading = true;
    private string? _error;
    private CancellationTokenSource? _searchDebounce;
    private readonly CancellationTokenSource _lifetimeCts = new();

    private bool _dialogOpen;
    private bool _saving;
    private Guid? _editingId;
    private string _formTitle = string.Empty;
    private string _formCategory = "Info";
    private string _formContent = string.Empty;
    private string _formExpiresDate = string.Empty;
    private bool _formIsPinned;
    private bool _formIsPublished = true;
    private string? _formError;
    private Dictionary<string, string[]> _fieldErrors = new(StringComparer.OrdinalIgnoreCase);

    private bool _deleteDialogOpen;
    private bool _deleting;
    private AnnouncementDto? _deleteTarget;

    protected override async Task OnInitializedAsync()
    {
        await AuthProvider.GetAuthenticationStateAsync();
        _canManage = AuthProvider.CurrentUser.Permissions.Contains(Permissions.AnnouncementManage);
        _query.OnlyActive = !_canManage;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _error = null;

        try
        {
            var res = await AnnouncementsService.GetAnnouncementsAsync(_query, _lifetimeCts.Token);
            ApplyResult(res);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _error = $"Koneksi database belum tersedia: {ex.Message}";
        }
        finally
        {
            _loading = false;
        }
    }

    private void ApplyResult(ApiResult<PagedResult<AnnouncementDto>> res)
    {
        if (res.IsSuccess && res.Data is not null)
        {
            _result = res.Data;
        }
        else
        {
            _error = res.ErrorMessage ?? "Gagal memuat pengumuman.";
        }
    }

    private void OnSearchChanged(string value)
    {
        _query.Search = value;
        _query.Page = 1;
        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
        _searchDebounce = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
        _ = DebouncedSearchAsync(_searchDebounce);
    }

    private async Task DebouncedSearchAsync(CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(250, cts.Token);
            var res = await AnnouncementsService.GetAnnouncementsAsync(_query, cts.Token);
            if (cts.IsCancellationRequested) return;
            await InvokeAsync(() =>
            {
                ApplyResult(res);
                StateHasChanged();
            });
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            await InvokeAsync(() =>
            {
                _error = $"Koneksi database belum tersedia: {ex.Message}";
                StateHasChanged();
            });
        }
    }

    private async Task OnCategoryChanged(string value)
    {
        _categoryFilter = value;
        _query.Category = string.IsNullOrWhiteSpace(value) ? null : value;
        _query.Page = 1;
        await LoadAsync();
    }

    private async Task OnPublishFilterChanged(string value)
    {
        _publishFilter = value;
        _query.IsPublished = bool.TryParse(value, out var b) ? b : null;
        _query.Page = 1;
        await LoadAsync();
    }

    private async Task OnPageChanged(int page)
    {
        _query.Page = page;
        await LoadAsync();
    }

    private void OpenCreateDialog()
    {
        _editingId = null;
        _formTitle = string.Empty;
        _formCategory = "Info";
        _formContent = string.Empty;
        _formExpiresDate = string.Empty;
        _formIsPinned = false;
        _formIsPublished = true;
        _formError = null;
        _fieldErrors.Clear();
        _dialogOpen = true;
    }

    private void OpenEditDialog(AnnouncementDto item)
    {
        _editingId = item.Id;
        _formTitle = item.Title;
        _formCategory = item.Category;
        _formContent = item.ContentMarkdown;
        _formExpiresDate = item.ExpiresAt.HasValue
            ? item.ExpiresAt.Value.ToLocalTime().ToString("yyyy-MM-dd")
            : string.Empty;
        _formIsPinned = item.IsPinned;
        _formIsPublished = item.IsPublished;
        _formError = null;
        _fieldErrors.Clear();
        _dialogOpen = true;
    }

    private async Task SaveAsync()
    {
        _saving = true;
        _formError = null;
        _fieldErrors.Clear();

        DateTime? expiresAtUtc = null;
        if (DateTime.TryParse(_formExpiresDate, out var parsedDate))
        {
            expiresAtUtc = DateTime.SpecifyKind(parsedDate.Date.AddDays(1).AddTicks(-1), DateTimeKind.Local).ToUniversalTime();
        }

        var request = new AnnouncementUpsertRequest
        {
            Title = _formTitle,
            Category = _formCategory,
            ContentMarkdown = _formContent,
            IsPinned = _formIsPinned,
            IsPublished = _formIsPublished,
            ExpiresAt = expiresAtUtc
        };

        try
        {
            var res = _editingId.HasValue
                ? await AnnouncementsService.UpdateAnnouncementAsync(_editingId.Value, request, _lifetimeCts.Token)
                : await AnnouncementsService.CreateAnnouncementAsync(request, AuthProvider.CurrentUser.Name, _lifetimeCts.Token);

            if (res.IsSuccess && res.Data is not null)
            {
                _dialogOpen = false;
                Sonner.Success("Pengumuman tersimpan", res.Data.Title);
                await LoadAsync();
            }
            else
            {
                _fieldErrors = new Dictionary<string, string[]>(res.ValidationErrors, StringComparer.OrdinalIgnoreCase);
                _formError = res.ValidationErrors.Count == 0 ? res.ErrorMessage : null;
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _formError = $"Gagal menyimpan ke database: {ex.Message}";
        }
        finally
        {
            _saving = false;
        }
    }

    private async Task TogglePinAsync(AnnouncementDto item)
    {
        try
        {
            var res = await AnnouncementsService.TogglePinAsync(item.Id, _lifetimeCts.Token);
            if (res.IsSuccess && res.Data is not null)
            {
                Sonner.Success(res.Data.IsPinned ? "Pengumuman disematkan" : "Sematan dilepas", res.Data.Title);
                await LoadAsync();
            }
            else
            {
                Sonner.Error("Gagal mengubah pin", res.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            Sonner.Error("Gagal mengubah pin", ex.Message);
        }
    }

    private void ConfirmDelete(AnnouncementDto item)
    {
        _deleteTarget = item;
        _deleteDialogOpen = true;
    }

    private async Task ExecuteDeleteAsync()
    {
        if (_deleteTarget is null) return;
        _deleting = true;

        try
        {
            var res = await AnnouncementsService.DeleteAnnouncementAsync(_deleteTarget.Id, _lifetimeCts.Token);
            _deleteDialogOpen = false;

            if (res.IsSuccess)
            {
                Sonner.Success("Pengumuman dihapus", $"\"{_deleteTarget.Title}\" berhasil dihapus.");
                _deleteTarget = null;
                await LoadAsync();
            }
            else
            {
                Sonner.Error("Gagal menghapus pengumuman", res.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            Sonner.Error("Gagal menghapus pengumuman", ex.Message);
        }
        finally
        {
            _deleting = false;
        }
    }

    private string? GetFieldError(string field)
        => _fieldErrors.TryGetValue(field, out var msgs) && msgs.Length > 0 ? msgs[0] : null;

    private static BadgeVariant GetCategoryBadgeVariant(string category) => category switch
    {
        "Penting" => BadgeVariant.Destructive,
        "Jadwal" => BadgeVariant.Default,
        "Pemeliharaan" => BadgeVariant.Outline,
        _ => BadgeVariant.Secondary
    };

    public void Dispose()
    {
        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
        _lifetimeCts.Cancel();
        _lifetimeCts.Dispose();
    }
}
