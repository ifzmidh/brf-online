using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using BrfOnline.Components.Models;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Routing;
using BrfModel = BrfOnline.Entities.Brf;
using BrfOnline.Validation;

namespace BrfOnline.Components.Pages.Brf;

public partial class Form
{
    private static readonly CultureInfo IdCulture = CultureInfo.GetCultureInfo("id-ID");
    private static readonly BrfDraftValidator DraftValidator = new();
    private static readonly BrfFinalValidator FinalValidator = new();
    private static (int Year, string[] Years) _targetYearsCache;
    private static string[] TargetYears
    {
        get
        {
            var currentYear = DateTime.Today.Year;
            if (_targetYearsCache.Year != currentYear || _targetYearsCache.Years is null)
            {
                _targetYearsCache = (currentYear, Enumerable.Range(currentYear, 6).Select(static y => y.ToString()).ToArray());
            }
            return _targetYearsCache.Years;
        }
    }
    private static readonly string[] StepTitles =
    [
        "Informasi Umum",
        "Deskripsi Kebutuhan",
        "Data Pendukung",
        "Analisa Bisnis",
        "Keterkaitan Fungsi",
        "Estimasi & Komentar",
        "Pengisi & Review"
    ];

    [Parameter] public Guid? Id { get; set; }

    private bool _isEdit => Id.HasValue;
    private BrfModel _model = new();
    private LookupData _lookups = new();
    private IReadOnlyList<HrisEmployee> _ownerEmployees = [];
    private string? _selectedOwnerId;
    private string? _selectedPicId;
    private Dictionary<string, string[]> _errors = new(StringComparer.OrdinalIgnoreCase);
    private List<StepItem> _stepItems = [];

    private int _currentStep;
    private bool _loading = true;
    private bool _saving;
    private bool _finalizing;
    private bool _isDirty;
    private string? _loadError;
    private string? _budgetText;

    private bool _leaveDialogOpen;
    private bool _finalizeDialogOpen;
    private string? _pendingNavigationUrl;
    private CancellationTokenSource? _validationDebounce;

    protected override async Task OnInitializedAsync()
    {
        var authTask = AuthStateProvider.GetAuthenticationStateAsync();
        var lookupTask = ApiClient.GetLookupsAsync();
        var brfTask = _isEdit && Id.HasValue ? ApiClient.GetBrfAsync(Id.Value) : null;

        if (brfTask is not null)
        {
            await Task.WhenAll(authTask, lookupTask, brfTask);
        }
        else
        {
            await Task.WhenAll(authTask, lookupTask);
        }

        var auth = authTask.Result;
        var userName = auth.User.Identity?.Name ?? string.Empty;

        var lookupRes = lookupTask.Result;
        if (lookupRes.IsSuccess && lookupRes.Data is not null)
        {
            _lookups = lookupRes.Data;
            _ownerEmployees = _lookups.HrisEmployees
                .Where(static e => BrfFinalValidator.AllowedOwnerLevels.Contains(e.Level))
                .ToList();
        }

        if (brfTask is not null)
        {
            var res = brfTask.Result;
            if (!res.IsSuccess || res.Data is null)
            {
                _loadError = res.ErrorMessage ?? "Dokumen tidak ditemukan.";
            }
            else if (res.Data.Status != BrfStatus.Draft)
            {
                _loadError = "Dokumen yang sudah difinalisasi tidak dapat diedit.";
            }
            else if (!string.Equals(res.Data.FilledBy, userName, StringComparison.OrdinalIgnoreCase))
            {
                _loadError = "Anda tidak memiliki izin mengubah dokumen BRF ini.";
            }
            else
            {
                _model = res.Data;
                _budgetText = _model.Estimation.AvailableBudget?.ToString("0");
                _selectedOwnerId = _ownerEmployees.FirstOrDefault(e => e.Name == _model.Description.Owner.Name)?.Id;
                _selectedPicId = _lookups.HrisEmployees.FirstOrDefault(e => e.Name == _model.Description.Pic.Name)?.Id;
            }
        }
        else
        {
            _model = new BrfModel
            {
                FilledBy = userName,
                FillDate = DateOnly.FromDateTime(DateTime.Today),
                Department = auth.User.FindFirst("department_id")?.Value ?? string.Empty
            };
        }

        RebuildStepItems();
        _loading = false;
    }

    private void RebuildStepItems()
    {
        var items = new List<StepItem>(StepTitles.Length);
        for (var idx = 0; idx < StepTitles.Length; idx++)
        {
            var hasErr = false;
            foreach (var key in _errors.Keys)
            {
                if (ValidationHelpers.GetStepForPath(key) == idx)
                {
                    hasErr = true;
                    break;
                }
            }
            items.Add(new StepItem
            {
                Title = StepTitles[idx],
                Description = hasErr ? "Perlu dilengkapi" : null,
                IsCompleted = idx < _currentStep && !hasErr
            });
        }
        _stepItems = items;
    }

    private void SetStep(int step)
    {
        _currentStep = step;
        RebuildStepItems();
    }

    private void PrevStep()
    {
        if (_currentStep <= 0) return;
        _currentStep--;
        RebuildStepItems();
    }

    private void MarkDirty()
    {
        _isDirty = true;
        var hasStepError = false;
        foreach (var key in _errors.Keys)
        {
            if (ValidationHelpers.GetStepForPath(key) == _currentStep)
            {
                hasStepError = true;
                break;
            }
        }
        if (!hasStepError) return;

        _validationDebounce?.Cancel();
        var debounce = new CancellationTokenSource();
        _validationDebounce = debounce;
        _ = RevalidateStepAfterDelayAsync(debounce);
    }

    private async Task RevalidateStepAfterDelayAsync(CancellationTokenSource debounce)
    {
        try
        {
            await Task.Delay(350, debounce.Token);
            await InvokeAsync(() =>
            {
                if (debounce.IsCancellationRequested) return;

                var currentStep = _currentStep;
                var validation = FinalValidator.Validate(_model);
                var allErrors = ValidationHelpers.ToErrorDictionary(validation);

                foreach (var key in _errors.Keys.Where(k => ValidationHelpers.GetStepForPath(k) == currentStep).ToList())
                {
                    _errors.Remove(key);
                }

                foreach (var pair in allErrors)
                {
                    if (ValidationHelpers.GetStepForPath(pair.Key) == currentStep)
                    {
                        _errors[pair.Key] = pair.Value;
                    }
                }

                RebuildStepItems();
                StateHasChanged();
            });
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (ReferenceEquals(_validationDebounce, debounce)) _validationDebounce = null;
            debounce.Dispose();
        }
    }

    private string? Err(string path) => ValidationHelpers.GetError(_errors, path);

    private static string DisplayOrDash(string? value)
        => string.IsNullOrWhiteSpace(value) ? "-" : value;

    private void OnOwnerSelected(string? empId)
    {
        _selectedOwnerId = empId;
        var emp = _ownerEmployees.FirstOrDefault(e => e.Id == empId);
        if (emp is not null)
        {
            _model.Description.Owner.Name = emp.Name;
            _model.Description.Owner.Level = emp.Level;
        }
        else
        {
            _model.Description.Owner.Name = string.Empty;
            _model.Description.Owner.Level = string.Empty;
        }
        MarkDirty();
    }

    private void OnPicSelected(string? empId)
    {
        _selectedPicId = empId;
        var emp = _lookups.HrisEmployees.FirstOrDefault(e => e.Id == empId);
        if (emp is not null)
        {
            _model.Description.Pic.Name = emp.Name;
            _model.Description.Pic.Email = emp.Email;
            _model.Description.Pic.Phone = emp.Phone;
        }
        MarkDirty();
    }

    private void NextStep()
    {
        var fullResult = FinalValidator.Validate(_model);
        var allErrors = ValidationHelpers.ToErrorDictionary(fullResult);

        foreach (var key in _errors.Keys.Where(k => ValidationHelpers.GetStepForPath(k) == _currentStep).ToList())
        {
            _errors.Remove(key);
        }

        var stepErrorCount = 0;
        foreach (var kv in allErrors)
        {
            if (ValidationHelpers.GetStepForPath(kv.Key) == _currentStep)
            {
                _errors[kv.Key] = kv.Value;
                stepErrorCount++;
            }
        }

        if (stepErrorCount > 0)
        {
            RebuildStepItems();
            Sonner.Error("Langkah belum lengkap", $"Lengkapi {stepErrorCount} isian wajib pada langkah ini sebelum melanjutkan.");
            return;
        }

        _currentStep++;
        RebuildStepItems();
    }

    public void Dispose()
    {
        _validationDebounce?.Cancel();
        _validationDebounce?.Dispose();
    }

    private void OnFillDateChanged(string val)
    {
        if (DateOnly.TryParse(val, out var d))
        {
            _model.FillDate = d;
            MarkDirty();
        }
    }

    private void OnQuarterChanged(string val)
    {
        _model.Estimation.TargetQuarter = int.TryParse(val, out var q) ? q : null;
        MarkDirty();
    }

    private void OnTargetYearChanged(string val)
    {
        _model.Estimation.TargetYear = int.TryParse(val, out var y) ? y : null;
        MarkDirty();
    }

    private void OnBudgetChanged(string val)
    {
        _budgetText = val;
        if (string.IsNullOrWhiteSpace(val))
        {
            _model.Estimation.AvailableBudget = null;
            MarkDirty();
            return;
        }

        Span<char> buffer = val.Length <= 64 ? stackalloc char[val.Length] : new char[val.Length];
        var len = 0;
        foreach (var c in val)
        {
            if (char.IsDigit(c) || c == '-')
            {
                buffer[len++] = c;
            }
        }

        var digits = buffer[..len];
        if (len == 0)
        {
            _model.Estimation.AvailableBudget = null;
        }
        else if (decimal.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out var amount))
        {
            _model.Estimation.AvailableBudget = amount;
        }

        MarkDirty();
    }

    private async Task SaveDraftAsync()
    {
        _errors.Clear();
        var validation = DraftValidator.Validate(_model);
        if (!validation.IsValid)
        {
            _errors = ValidationHelpers.ToErrorDictionary(validation);
            RebuildStepItems();
            Sonner.Error("Validasi Draft gagal", "Lengkapi Usulan Kebutuhan terlebih dahulu.");
            return;
        }

        _saving = true;
        var res = _isEdit && Id.HasValue
            ? await ApiClient.UpdateBrfAsync(Id.Value, _model)
            : await ApiClient.CreateBrfAsync(_model);
        _saving = false;

        if (res.IsSuccess && res.Data is not null)
        {
            _isDirty = false;
            Sonner.Success("Draft tersimpan", $"\"{res.Data.Title}\" berhasil disimpan.");
            Nav.NavigateTo(AppRoutes.BrfDetailUrl(res.Data.Id));
        }
        else
        {
            _errors = new Dictionary<string, string[]>(res.ValidationErrors, StringComparer.OrdinalIgnoreCase);
            RebuildStepItems();
            Sonner.Error("Gagal menyimpan draft", res.ErrorMessage);
        }
    }

    private async Task FinalizeAsync()
    {
        _errors.Clear();
        _finalizing = true;

        var saveRes = _isEdit && Id.HasValue
            ? await ApiClient.UpdateBrfAsync(Id.Value, _model)
            : await ApiClient.CreateBrfAsync(_model);

        if (!saveRes.IsSuccess || saveRes.Data is null)
        {
            _finalizing = false;
            _finalizeDialogOpen = false;
            _errors = new Dictionary<string, string[]>(saveRes.ValidationErrors, StringComparer.OrdinalIgnoreCase);
            JumpToFirstErrorStep();
            Sonner.Error("Gagal menyimpan sebelum finalisasi", saveRes.ErrorMessage);
            return;
        }

        _model = saveRes.Data;
        Id = saveRes.Data.Id;
        _isDirty = false;

        var finRes = await ApiClient.FinalizeBrfAsync(saveRes.Data.Id);
        _finalizing = false;
        _finalizeDialogOpen = false;

        if (finRes.IsSuccess && finRes.Data is not null)
        {
            Sonner.Success("Dokumen difinalisasi", $"Nomor dokumen terbit: {finRes.Data.DocumentNumber}");
            Nav.NavigateTo(AppRoutes.BrfDetailUrl(finRes.Data.Id));
        }
        else
        {
            _errors = new Dictionary<string, string[]>(finRes.ValidationErrors, StringComparer.OrdinalIgnoreCase);
            JumpToFirstErrorStep();
            Sonner.Error("Finalisasi gagal", finRes.ErrorMessage ?? "Periksa kembali isian yang belum lengkap.");
        }
    }

    private void JumpToFirstErrorStep()
    {
        if (_errors.Count == 0) return;
        _currentStep = _errors.Keys.Select(ValidationHelpers.GetStepForPath).Min();
        RebuildStepItems();
    }

    private void HandleBeforeInternalNavigation(LocationChangingContext context)
    {
        if (_isDirty && !_leaveDialogOpen)
        {
            context.PreventNavigation();
            _pendingNavigationUrl = context.TargetLocation;
            _leaveDialogOpen = true;
        }
    }

    private void ConfirmLeaveAsync()
    {
        _isDirty = false;
        _leaveDialogOpen = false;
        if (!string.IsNullOrEmpty(_pendingNavigationUrl))
        {
            Nav.NavigateTo(_pendingNavigationUrl);
        }
    }
}
