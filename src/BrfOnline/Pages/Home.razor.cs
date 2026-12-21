using Microsoft.AspNetCore.Components.Authorization;
using BrfOnline.Auth;
using BrfOnline.Models;

namespace BrfOnline.Pages;

public partial class Home
{
    private bool _loading = true;
    private string? _error;
    private List<Brf> _brfs = [];
    private List<Brf> _topBrfs = [];
    private List<DashboardStat> _stats = [];
    private List<string> _updates = [];

    private string RoleContext => AuthProvider.CurrentUser.Role;
    private string Greeting => AuthProvider.CurrentUser.Role switch
    {
        "Pemohon" => "Selamat datang kembali",
        "Admin" => "Ringkasan BRF",
        _ => "Pusat kerja"
    };

    private string DashboardDescription => AuthProvider.CurrentUser.Role switch
    {
        "Pemohon" => "Pantau pengajuan dan lanjutkan dokumen BRF yang masih perlu diselesaikan.",
        "Admin" => "Pantau alur dokumen BRF dan aktivitas terbaru di seluruh fungsi.",
        _ when AuthProvider.CurrentUser.Permissions.Contains(Permissions.ConclusionWrite) && AuthProvider.CurrentUser.Permissions.Contains(Permissions.ScoreWrite)
            => "Kelola review dan penilaian BRF.",
        _ when AuthProvider.CurrentUser.Permissions.Contains(Permissions.ConclusionWrite)
            => "Tinjau pengajuan BRF yang menunggu keputusan Business Solution.",
        _ => "Pantau BRF yang siap dinilai dan hasil penilaian terbaru."
    };

    private string TopListDescription => AuthProvider.CurrentUser.Role == "Pemohon"
        ? "Pengajuan BRF terbaru Anda."
        : "Dokumen BRF terbaru Anda.";

    protected override void OnInitialized()
    {
        AuthProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
    }

    protected override async Task OnInitializedAsync()
    {
        await AuthProvider.GetAuthenticationStateAsync();
        await LoadAsync();
    }

    private async void OnAuthenticationStateChanged(Task<AuthenticationState> _)
    {
        await InvokeAsync(async () =>
        {
            await LoadAsync();
            StateHasChanged();
        });
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _error = null;
        StateHasChanged();

        var result = await ApiClient.GetBrfsAsync(new BrfListQuery
        {
            Page = 1,
            PageSize = 100,
            SortBy = "updatedAt",
            SortDir = "desc"
        });

        if (!result.IsSuccess || result.Data is null)
        {
            _error = result.ErrorMessage ?? "Gagal memuat data BRF.";
            _loading = false;
            StateHasChanged();
            return;
        }

        _brfs = result.Data.Items;
        BuildStats();
        BuildUpdates();
        BuildTopBrfs();
        _loading = false;
        StateHasChanged();
    }

    private void BuildStats()
    {
        var drafts = _brfs.Count(x => x.Status == BrfStatus.Draft);
        var finals = _brfs.Count(x => x.Status == BrfStatus.Final);
        var reviewed = _brfs.Count(x => x.Status == BrfStatus.Reviewed);
        var scored = _brfs.Count(x => x.Status == BrfStatus.Scored);
        var scores = _brfs.Where(x => x.TotalScore.HasValue).Select(x => x.TotalScore!.Value).ToArray();
        var canReview = AuthProvider.CurrentUser.Permissions.Contains(Permissions.ConclusionWrite);
        var canScore = AuthProvider.CurrentUser.Permissions.Contains(Permissions.ScoreWrite);

        if (AuthProvider.CurrentUser.Role == "Pemohon")
        {
            _stats =
            [
                new("Total Pengajuan", _brfs.Count),
                new("Draft", drafts),
                new("Menunggu Review", finals),
                new("Selesai", reviewed + scored)
            ];
        }
        else if (canReview && canScore)
        {
            _stats =
            [
                new("Perlu Direview", finals),
                new("Siap Dinilai", reviewed),
                new("Sudah Dinilai", scored),
                new("Total Dokumen Aktif", finals + reviewed + scored)
            ];
        }
        else if (canReview)
        {
            _stats =
            [
                new("Perlu Direview", finals),
                new("Sudah Direview", reviewed),
                new("Total Dokumen Aktif", finals + reviewed + scored),
                new("Sudah Dinilai", scored)
            ];
        }
        else if (canScore)
        {
            _stats =
            [
                new("Menunggu Penilaian", reviewed),
                new("Sudah Dinilai", scored),
                new("Total BRF Final", finals + reviewed + scored),
                new("Skor Rata-rata", scores.Length == 0 ? 0 : (int)Math.Round(scores.Average()))
            ];
        }
        else
        {
            _stats =
            [
                new("Total BRF", _brfs.Count),
                new("Menunggu Review", finals),
                new("Reviewed", reviewed),
                new("Scored", scored)
            ];
        }
    }

    private void BuildUpdates()
    {
        var items = new List<string>();
        var role = AuthProvider.CurrentUser.Role;
        var finals = _brfs.Count(x => x.Status == BrfStatus.Final);
        var reviewed = _brfs.Count(x => x.Status == BrfStatus.Reviewed);
        var drafts = _brfs.Count(x => x.Status == BrfStatus.Draft);

        if (role == "Pemohon")
        {
            if (drafts > 0) items.Add($"{drafts} draft belum difinalisasi.");
            if (finals > 0) items.Add($"{finals} BRF menunggu review.");
        }
        else
        {
            if (AuthProvider.CurrentUser.Permissions.Contains(Permissions.ConclusionWrite) && finals > 0)
                items.Add($"{finals} BRF baru menunggu review.");
            if (AuthProvider.CurrentUser.Permissions.Contains(Permissions.ScoreWrite) && reviewed > 0)
                items.Add($"{reviewed} BRF siap untuk penilaian.");
        }

        var latest = _brfs.OrderByDescending(x => x.UpdatedAt).FirstOrDefault();
        if (latest is not null)
            items.Add($"Pembaruan terbaru: {latest.Title} ({latest.UpdatedAt.ToLocalTime():dd MMM HH:mm}).");

        _updates = items.Take(4).ToList();
    }

    private void BuildTopBrfs()
    {
        var canReviewOrScore = AuthProvider.CurrentUser.Permissions.Contains(Permissions.ConclusionWrite)
            || AuthProvider.CurrentUser.Permissions.Contains(Permissions.ScoreWrite);

        _topBrfs = canReviewOrScore
            ? _brfs.OrderBy(x => x.Status switch
                {
                    BrfStatus.Final => 0,
                    BrfStatus.Reviewed => 1,
                    BrfStatus.Scored => 2,
                    _ => 3
                })
                .ThenByDescending(x => x.UpdatedAt)
                .Take(5)
                .ToList()
            : _brfs.OrderByDescending(x => x.UpdatedAt).Take(5).ToList();
    }

    private void NavigateToCreateBrf() => Nav.NavigateTo("/brf/new");
    private void NavigateToBrfList() => Nav.NavigateTo("/brf");

    public void Dispose()
    {
        AuthProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
    }

    private sealed record DashboardStat(string Label, int Value);
}

