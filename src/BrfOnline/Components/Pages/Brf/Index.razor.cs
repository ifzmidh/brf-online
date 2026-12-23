using Microsoft.AspNetCore.Components.Authorization;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfModel = BrfOnline.Entities.Brf;

namespace BrfOnline.Components.Pages.Brf;

public partial class Index
{
    private static readonly BrfStatus[] StatusValues = Enum.GetValues<BrfStatus>();

    private readonly BrfListQuery _query = new() { PageSize = 10 };
    private LookupData _lookups = new();
    private PagedResult<BrfModel>? _result;
    private string? _statusFilter;
    private bool _loading = true;
    private bool _disposed;
    private string? _error;
    private string _currentUserName = string.Empty;
    private CancellationTokenSource? _searchDebounce;

    private BrfModel? _deleteTarget;
    private bool _deleteDialogOpen;
    private bool _deleting;

    private BrfModel? _pdfTarget;
    private bool _pdfOpen;

    protected override async Task OnInitializedAsync()
    {
        AuthStateProvider.AuthenticationStateChanged += OnAuthChanged;
        await UpdateCurrentUserAsync();

        var lookupsTask = ApiClient.GetLookupsAsync();
        var listTask = ApiClient.GetBrfsAsync(_query);
        await Task.WhenAll(lookupsTask, listTask);

        var lookupRes = lookupsTask.Result;
        if (lookupRes.IsSuccess && lookupRes.Data is not null)
        {
            _lookups = lookupRes.Data;
        }

        ApplyListResult(listTask.Result);
        _loading = false;
    }

    private async Task UpdateCurrentUserAsync()
    {
        var state = await AuthStateProvider.GetAuthenticationStateAsync();
        _currentUserName = state.User.Identity?.Name ?? string.Empty;
    }

    private async void OnAuthChanged(Task<AuthenticationState> task)
    {
        if (_disposed) return;
        try
        {
            await InvokeAsync(async () =>
            {
                if (_disposed) return;
                var state = await task;
                _currentUserName = state.User.Identity?.Name ?? string.Empty;
                _query.Page = 1;
                await LoadAsync();
                StateHasChanged();
            });
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _error = null;

        var res = await ApiClient.GetBrfsAsync(_query);
        ApplyListResult(res);
        _loading = false;
    }

    private void ApplyListResult(ApiResult<PagedResult<BrfModel>> res)
    {
        if (res.IsSuccess)
        {
            _result = res.Data;
            _error = null;
        }
        else
        {
            _error = res.ErrorMessage ?? "Terjadi kesalahan saat memuat daftar BRF.";
        }
    }

    private void OnSearchChanged(string val)
    {
        _query.Search = string.IsNullOrWhiteSpace(val) ? null : val;
        _query.Page = 1;

        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
        var cts = new CancellationTokenSource();
        _searchDebounce = cts;
        _ = DebouncedSearchAsync(cts);
    }

    private async Task DebouncedSearchAsync(CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(250, cts.Token);
            var res = await ApiClient.GetBrfsAsync(_query, cts.Token);
            if (cts.IsCancellationRequested) return;
            await InvokeAsync(() =>
            {
                ApplyListResult(res);
                StateHasChanged();
            });
        }
        catch (OperationCanceledException)
        {
        }
    }

    private Task OnStatusChanged(string val)
    {
        _statusFilter = val;
        _query.Status = Enum.TryParse<BrfStatus>(val, out var parsed) ? parsed : null;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task OnDepartmentChanged(string val)
    {
        _query.DepartmentId = string.IsNullOrWhiteSpace(val) ? null : val;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task OnRequestTypeChanged(string val)
    {
        _query.RequestType = string.IsNullOrWhiteSpace(val) ? null : val;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task ToggleSort(string col)
    {
        if (_query.SortBy == col)
        {
            _query.SortDir = _query.SortDir == "asc" ? "desc" : "asc";
        }
        else
        {
            _query.SortBy = col;
            _query.SortDir = "asc";
        }
        return LoadAsync();
    }

    private Task OnPageChanged(int page)
    {
        _query.Page = page;
        return LoadAsync();
    }

    private void OpenPdf(BrfModel item)
    {
        _pdfTarget = item;
        _pdfOpen = true;
    }

    private void ConfirmDelete(BrfModel item)
    {
        _deleteTarget = item;
        _deleteDialogOpen = true;
    }

    private async Task ExecuteDeleteAsync()
    {
        if (_deleteTarget is null) return;
        _deleting = true;
        var res = await ApiClient.DeleteBrfAsync(_deleteTarget.Id);
        _deleting = false;
        _deleteDialogOpen = false;

        if (res.IsSuccess)
        {
            Sonner.Success("Draft dihapus", $"\"{_deleteTarget.Title}\" berhasil dihapus.");
            _deleteTarget = null;
            await LoadAsync();
        }
        else
        {
            Sonner.Error("Gagal menghapus", res.ErrorMessage);
        }
    }

    public void Dispose()
    {
        _disposed = true;
        AuthStateProvider.AuthenticationStateChanged -= OnAuthChanged;
        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
    }
}
