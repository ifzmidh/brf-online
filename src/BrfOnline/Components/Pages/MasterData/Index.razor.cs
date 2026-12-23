using BrfOnline.Dtos;

namespace BrfOnline.Components.Pages.MasterData;

public partial class Index
{
    private readonly UserListQuery _query = new() { PageSize = 10 };
    private PagedResult<UserDto>? _result;
    private List<RoleDto> _roles = [];
    private List<DepartmentDto> _departments = [];
    private string? _roleFilter;
    private string? _departmentFilter;
    private string? _statusFilter;
    private bool _loading = true;
    private string? _error;
    private CancellationTokenSource? _searchDebounce;
    private readonly CancellationTokenSource _lifetimeCts = new();

    private bool _dialogOpen;
    private bool _saving;
    private Guid? _editingId;
    private string _formFullName = string.Empty;
    private string _formEmail = string.Empty;
    private string _formPassword = string.Empty;
    private string _formRoleId = string.Empty;
    private string _formDepartmentId = string.Empty;
    private string? _formDescription;
    private bool _formIsActive = true;
    private string? _formError;
    private Dictionary<string, string[]> _fieldErrors = new(StringComparer.OrdinalIgnoreCase);

    private bool _deleteDialogOpen;
    private bool _deleting;
    private UserDto? _deleteTarget;

    protected override async Task OnInitializedAsync()
    {
        _loading = true;
        _error = null;

        try
        {
            var rolesTask = MasterDataService.GetActiveRolesAsync(_lifetimeCts.Token);
            var deptsTask = MasterDataService.GetActiveDepartmentsAsync(_lifetimeCts.Token);
            var usersTask = MasterDataService.GetUsersAsync(_query, _lifetimeCts.Token);

            await Task.WhenAll(rolesTask, deptsTask, usersTask);

            if (rolesTask.Result.IsSuccess && rolesTask.Result.Data is not null)
                _roles = rolesTask.Result.Data;
            if (deptsTask.Result.IsSuccess && deptsTask.Result.Data is not null)
                _departments = deptsTask.Result.Data;

            ApplyUsersResult(usersTask.Result);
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

    private async Task LoadAsync()
    {
        _loading = true;
        _error = null;

        try
        {
            var res = await MasterDataService.GetUsersAsync(_query, _lifetimeCts.Token);
            ApplyUsersResult(res);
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

    private void ApplyUsersResult(ApiResult<PagedResult<UserDto>> res)
    {
        if (res.IsSuccess)
        {
            _result = res.Data;
            _error = null;
        }
        else
        {
            _error = res.ErrorMessage ?? "Gagal memuat data pengguna.";
        }
    }

    private void OnSearchChanged(string val)
    {
        _query.Search = string.IsNullOrWhiteSpace(val) ? null : val;
        _query.Page = 1;

        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
        var cts = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
        _searchDebounce = cts;
        _ = DebouncedSearchAsync(cts);
    }

    private async Task DebouncedSearchAsync(CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(250, cts.Token);
            var res = await MasterDataService.GetUsersAsync(_query, cts.Token);
            if (cts.IsCancellationRequested) return;
            await InvokeAsync(() =>
            {
                ApplyUsersResult(res);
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

    private Task OnRoleFilterChanged(string val)
    {
        _roleFilter = val;
        _query.RoleId = Guid.TryParse(val, out var id) ? id : null;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task OnDepartmentFilterChanged(string val)
    {
        _departmentFilter = val;
        _query.DepartmentId = Guid.TryParse(val, out var id) ? id : null;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task OnStatusFilterChanged(string val)
    {
        _statusFilter = val;
        _query.IsActive = bool.TryParse(val, out var parsed) ? parsed : null;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task OnPageChanged(int page)
    {
        _query.Page = page;
        return LoadAsync();
    }

    private void OpenCreateDialog()
    {
        _editingId = null;
        _formFullName = string.Empty;
        _formEmail = string.Empty;
        _formPassword = string.Empty;
        _formRoleId = string.Empty;
        _formDepartmentId = string.Empty;
        _formDescription = null;
        _formIsActive = true;
        _formError = null;
        _fieldErrors.Clear();
        _dialogOpen = true;
    }

    private void OpenEditDialog(UserDto user)
    {
        _editingId = user.Id;
        _formFullName = user.FullName;
        _formEmail = user.Email;
        _formPassword = string.Empty;
        _formRoleId = user.RoleId.ToString();
        _formDepartmentId = user.DepartmentId.ToString();
        _formDescription = user.Description;
        _formIsActive = user.IsActive;
        _formError = null;
        _fieldErrors.Clear();
        _dialogOpen = true;
    }

    private string? GetFieldError(string key)
        => _fieldErrors.TryGetValue(key, out var errs) && errs.Length > 0 ? errs[0] : null;

    private async Task SaveAsync()
    {
        _saving = true;
        _formError = null;
        _fieldErrors.Clear();

        _ = Guid.TryParse(_formRoleId, out var roleId);
        _ = Guid.TryParse(_formDepartmentId, out var deptId);

        try
        {
            var res = _editingId.HasValue
                ? await MasterDataService.UpdateUserAsync(_editingId.Value, new UpdateUserRequest
                {
                    FullName = _formFullName,
                    Email = _formEmail,
                    NewPassword = string.IsNullOrEmpty(_formPassword) ? null : _formPassword,
                    RoleId = roleId,
                    DepartmentId = deptId,
                    Description = _formDescription,
                    IsActive = _formIsActive
                }, _lifetimeCts.Token)
                : await MasterDataService.CreateUserAsync(new CreateUserRequest
                {
                    FullName = _formFullName,
                    Email = _formEmail,
                    Password = _formPassword,
                    RoleId = roleId,
                    DepartmentId = deptId,
                    Description = _formDescription,
                    IsActive = _formIsActive
                }, _lifetimeCts.Token);

            if (res.IsSuccess && res.Data is not null)
            {
                _dialogOpen = false;
                Sonner.Success("Pengguna tersimpan", $"{res.Data.FullName} ({res.Data.Email})");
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

    private void ConfirmDelete(UserDto user)
    {
        _deleteTarget = user;
        _deleteDialogOpen = true;
    }

    private async Task ExecuteDeleteAsync()
    {
        if (_deleteTarget is null) return;
        _deleting = true;

        try
        {
            var res = await MasterDataService.DeleteUserAsync(_deleteTarget.Id, _lifetimeCts.Token);
            _deleteDialogOpen = false;

            if (res.IsSuccess)
            {
                Sonner.Success("Pengguna dihapus", $"\"{_deleteTarget.FullName}\" berhasil dihapus.");
                _deleteTarget = null;
                await LoadAsync();
            }
            else
            {
                Sonner.Error("Gagal menghapus pengguna", res.ErrorMessage);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _deleteDialogOpen = false;
            Sonner.Error("Gagal menghapus", ex.Message);
        }
        finally
        {
            _deleting = false;
        }
    }

    public void Dispose()
    {
        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
        _lifetimeCts.Cancel();
        _lifetimeCts.Dispose();
    }
}
