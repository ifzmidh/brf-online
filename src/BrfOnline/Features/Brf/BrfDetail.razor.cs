using Microsoft.AspNetCore.Components;
using BrfOnline.Models;
using BrfModel = BrfOnline.Models.Brf;

namespace BrfOnline.Features.Brf;

public partial class BrfDetail
{
    [Parameter] public Guid Id { get; set; }

    private BrfModel? _brf;
    private List<BrfHistoryItem> _sortedHistory = [];
    private LookupData _lookups = new();
    private Conclusion _conclusionForm = new();
    private bool _loading = true;
    private string? _error;
    private string _activeTab = "isian";
    private string _currentUserName = string.Empty;
    private bool _finalizeDialogOpen;
    private bool _finalizing;
    private bool _savingConclusion;
    private bool _pdfOpen;
    private string? _conclusionCategoryError;
    private string? _conclusionRecommendationError;
    private Dictionary<string, string[]> _finalizeErrors = new(StringComparer.OrdinalIgnoreCase);

    protected override async Task OnInitializedAsync()
    {
        var authTask = AuthStateProvider.GetAuthenticationStateAsync();
        var lookupTask = ApiClient.GetLookupsAsync();
        var brfTask = ApiClient.GetBrfAsync(Id);

        await Task.WhenAll(authTask, lookupTask, brfTask);

        _currentUserName = authTask.Result.User.Identity?.Name ?? string.Empty;

        var lookupRes = lookupTask.Result;
        if (lookupRes.IsSuccess && lookupRes.Data is not null)
        {
            _lookups = lookupRes.Data;
        }

        ApplyBrfResult(brfTask.Result);
        _loading = false;
    }

    private async Task LoadAsync()
    {
        _loading = true;
        var res = await ApiClient.GetBrfAsync(Id);
        ApplyBrfResult(res);
        _loading = false;
    }

    private void ApplyBrfResult(ApiResult<BrfModel> res)
    {
        if (res.IsSuccess && res.Data is not null)
        {
            SetBrf(res.Data);
            _error = null;
        }
        else
        {
            _error = res.ErrorMessage;
        }
    }

    private void SetBrf(BrfModel brf)
    {
        _brf = brf;
        _sortedHistory = brf.History.OrderByDescending(static x => x.Timestamp).ToList();
        _conclusionForm = new Conclusion
        {
            Category = brf.Conclusion.Category,
            CategoryNote = brf.Conclusion.CategoryNote,
            Recommendation = brf.Conclusion.Recommendation
        };
    }

    private async Task FinalizeAsync()
    {
        if (_brf is null) return;
        _finalizeErrors.Clear();
        _finalizing = true;

        var res = await ApiClient.FinalizeBrfAsync(_brf.Id);
        _finalizing = false;
        _finalizeDialogOpen = false;

        if (res.IsSuccess && res.Data is not null)
        {
            SetBrf(res.Data);
            ToastService.Success("Dokumen difinalisasi", $"Nomor dokumen terbit: {res.Data.DocumentNumber}");
        }
        else
        {
            _finalizeErrors = new Dictionary<string, string[]>(res.ValidationErrors, StringComparer.OrdinalIgnoreCase);
            ToastService.Error("Finalisasi gagal", res.ErrorMessage ?? "Dokumen belum lengkap.");
        }
    }

    private async Task SaveConclusionAsync()
    {
        if (_brf is null) return;
        _conclusionCategoryError = string.IsNullOrWhiteSpace(_conclusionForm.Category) ? "Kategori Requirement wajib dipilih." : null;
        _conclusionRecommendationError = string.IsNullOrWhiteSpace(_conclusionForm.Recommendation) ? "Rekomendasi wajib diisi." : null;

        if (_conclusionCategoryError is not null || _conclusionRecommendationError is not null)
        {
            return;
        }

        _savingConclusion = true;
        var res = await ApiClient.SaveConclusionAsync(_brf.Id, _conclusionForm);
        _savingConclusion = false;

        if (res.IsSuccess && res.Data is not null)
        {
            SetBrf(res.Data);
            ToastService.Success("Ulasan tersimpan", $"Status dokumen: {_brf.Status}");
        }
        else
        {
            ToastService.Error("Gagal menyimpan ulasan", res.ErrorMessage);
        }
    }

    private Task HandleScoreSavedAsync(BrfScore score) => LoadAsync();
}
