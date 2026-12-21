using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using BrfOnline.Models;
using BrfModel = BrfOnline.Models.Brf;

namespace BrfOnline.Features.Brf;

public partial class BrfList
{
    private readonly BrfListQuery _query = new() { PageSize = 10 };
    private LookupData _lookups = new();
    private PagedResult<BrfModel>? _result;
    private string? _statusFilter;
    private bool _loading = true;
    private string? _error;
    private string _currentUserName = string.Empty;

    private BrfModel? _deleteTarget;
    private bool _deleteDialogOpen;
    private bool _deleting;

    private BrfModel? _pdfTarget;
    private bool _pdfOpen;

    protected override async Task OnInitializedAsync()
    {
        AuthStateProvider.AuthenticationStateChanged += OnAuthChanged;
        await UpdateCurrentUserAsync();
        var lookupRes = await ApiClient.GetLookupsAsync();
        if (lookupRes.IsSuccess && lookupRes.Data is not null)
        {
            _lookups = lookupRes.Data;
        }
        await LoadAsync();
    }

    private async Task UpdateCurrentUserAsync()
    {
        var state = await AuthStateProvider.GetAuthenticationStateAsync();
        _currentUserName = state.User.Identity?.Name ?? string.Empty;
    }

    private async void OnAuthChanged(Task<AuthenticationState> task)
    {
        await UpdateCurrentUserAsync();
        _query.Page = 1;
        await InvokeAsync(LoadAsync);
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _error = null;
        StateHasChanged();

        var res = await ApiClient.GetBrfsAsync(_query);
        if (res.IsSuccess)
        {
            _result = res.Data;
        }
        else
        {
            _error = res.ErrorMessage ?? "Terjadi kesalahan saat memuat daftar BRF.";
        }

        _loading = false;
        StateHasChanged();
    }

    private Task OnSearchChanged(string? val)
    {
        _query.Search = val;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task OnStatusChanged(string? val)
    {
        _statusFilter = val;
        _query.Status = Enum.TryParse<BrfStatus>(val, out var parsed) ? parsed : null;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task OnDepartmentChanged(string? val)
    {
        _query.DepartmentId = string.IsNullOrWhiteSpace(val) ? null : val;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task OnRequestTypeChanged(string? val)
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
            ToastService.Success("Draft dihapus", $"\"{_deleteTarget.Title}\" berhasil dihapus.");
            _deleteTarget = null;
            await LoadAsync();
        }
        else
        {
            ToastService.Error("Gagal menghapus", res.ErrorMessage);
        }
    }

    public void Dispose()
    {
        AuthStateProvider.AuthenticationStateChanged -= OnAuthChanged;
    }
}



