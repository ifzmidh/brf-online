using Microsoft.AspNetCore.Components.Authorization;
using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Routing;
using BrfModel = BrfOnline.Models.Brf;

namespace BrfOnline.Views.Dashboard;

public partial class Index
{
    private bool _loading = true;
    private string? _error;
    private List<BrfModel> _topBrfs = [];
    private List<DashboardStat> _stats = [];
    private List<string> _updates = [];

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
            return;
        }

        BuildDashboardData(result.Data.Items);
        _loading = false;
    }

    private void BuildDashboardData(List<BrfModel> brfs)
    {
        var drafts = 0;
        var finals = 0;
        var reviewed = 0;
        var scored = 0;
        decimal scoreSum = 0;
        var scoreCount = 0;
        BrfModel? latest = null;

        foreach (var item in brfs)
        {
            switch (item.Status)
            {
                case BrfStatus.Draft: drafts++; break;
                case BrfStatus.Final: finals++; break;
                case BrfStatus.Reviewed: reviewed++; break;
                case BrfStatus.Scored: scored++; break;
            }

            if (item.TotalScore.HasValue)
            {
                scoreSum += item.TotalScore.Value;
                scoreCount++;
            }

            if (latest is null || item.UpdatedAt > latest.UpdatedAt)
            {
                latest = item;
            }
        }

        var user = AuthProvider.CurrentUser;
        var canReview = user.Permissions.Contains(Permissions.ConclusionWrite);
        var canScore = user.Permissions.Contains(Permissions.ScoreWrite);

        _stats = user.Role == "Pemohon"
            ? [
                new("Total Pengajuan", brfs.Count),
                new("Draft", drafts),
                new("Menunggu Review", finals),
                new("Selesai", reviewed + scored)
            ]
            : canReview && canScore
            ? [
                new("Perlu Direview", finals),
                new("Siap Dinilai", reviewed),
                new("Sudah Dinilai", scored),
                new("Total Dokumen Aktif", finals + reviewed + scored)
            ]
            : canReview
            ? [
                new("Perlu Direview", finals),
                new("Sudah Direview", reviewed),
                new("Total Dokumen Aktif", finals + reviewed + scored),
                new("Sudah Dinilai", scored)
            ]
            : canScore
            ? [
                new("Menunggu Penilaian", reviewed),
                new("Sudah Dinilai", scored),
                new("Total BRF Final", finals + reviewed + scored),
                new("Skor Rata-rata", scoreCount == 0 ? 0 : (int)Math.Round(scoreSum / scoreCount))
            ]
            : [
                new("Total BRF", brfs.Count),
                new("Menunggu Review", finals),
                new("Reviewed", reviewed),
                new("Scored", scored)
            ];

        var updates = new List<string>(4);
        if (user.Role == "Pemohon")
        {
            if (drafts > 0) updates.Add($"{drafts} draft belum difinalisasi.");
            if (finals > 0) updates.Add($"{finals} BRF menunggu review.");
        }
        else
        {
            if (canReview && finals > 0) updates.Add($"{finals} BRF baru menunggu review.");
            if (canScore && reviewed > 0) updates.Add($"{reviewed} BRF siap untuk penilaian.");
        }

        if (latest is not null && updates.Count < 4)
        {
            updates.Add($"Pembaruan terbaru: {latest.Title} ({latest.UpdatedAt.ToLocalTime():dd MMM HH:mm}).");
        }
        _updates = updates;

        _topBrfs = (canReview || canScore)
            ? brfs.OrderBy(static x => x.Status switch
                {
                    BrfStatus.Final => 0,
                    BrfStatus.Reviewed => 1,
                    BrfStatus.Scored => 2,
                    _ => 3
                })
                .ThenByDescending(static x => x.UpdatedAt)
                .Take(5)
                .ToList()
            : brfs.Take(5).ToList();
    }

    private void NavigateToCreateBrf() => Nav.NavigateTo(AppRoutes.BrfCreate);
    private void NavigateToBrfList() => Nav.NavigateTo(AppRoutes.BrfList);

    public void Dispose()
    {
        AuthProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
    }

    private sealed record DashboardStat(string Label, int Value);
}
