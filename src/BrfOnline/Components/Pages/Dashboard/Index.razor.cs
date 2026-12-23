using Microsoft.AspNetCore.Components.Authorization;
using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Routing;

namespace BrfOnline.Components.Pages.Dashboard;

public partial class Index
{
    private bool _loading = true;
    private bool _disposed;
    private string? _error;
    private List<BrfDashboardSummaryItem> _topBrfs = [];
    private List<DashboardStat> _stats = [];
    private List<string> _updates = [];
    private List<AnnouncementDto> _announcements = [];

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
        if (_disposed) return;
        try
        {
            await InvokeAsync(async () =>
            {
                if (_disposed) return;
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

        var summaryTask = ApiClient.GetDashboardSummaryAsync();
        var announcementsTask = LoadAnnouncementsSafeAsync();

        await Task.WhenAll(summaryTask, announcementsTask);
        var result = summaryTask.Result;
        _announcements = announcementsTask.Result;

        if (!result.IsSuccess || result.Data is null)
        {
            _error = result.ErrorMessage ?? "Gagal memuat data BRF.";
            _loading = false;
            return;
        }

        BuildDashboardData(result.Data);
        _loading = false;
    }

    private async Task<List<AnnouncementDto>> LoadAnnouncementsSafeAsync()
    {
        try
        {
            var res = await AnnouncementsService.GetActiveAnnouncementsAsync(3);
            return res.IsSuccess && res.Data is not null ? res.Data : [];
        }
        catch
        {
            return [];
        }
    }

    private void BuildDashboardData(BrfDashboardSummary summary)
    {
        var drafts = summary.DraftCount;
        var finals = summary.FinalCount;
        var reviewed = summary.ReviewedCount;
        var scored = summary.ScoredCount;

        var user = AuthProvider.CurrentUser;
        var canReview = user.Permissions.Contains(Permissions.ConclusionWrite);
        var canScore = user.Permissions.Contains(Permissions.ScoreWrite);

        _stats = user.Role == "Pemohon"
            ? [
                new("Total Pengajuan", summary.TotalCount),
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
                new("Skor Rata-rata", summary.AverageScore)
            ]
            : [
                new("Total BRF", summary.TotalCount),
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

        if (!string.IsNullOrWhiteSpace(summary.LatestTitle) && summary.LatestUpdatedAt.HasValue && updates.Count < 4)
        {
            updates.Add($"Pembaruan terbaru: {summary.LatestTitle} ({summary.LatestUpdatedAt.Value.ToLocalTime():dd MMM HH:mm}).");
        }
        _updates = updates;
        _topBrfs = summary.TopBrfs;
    }

    private void NavigateToCreateBrf() => Nav.NavigateTo(AppRoutes.BrfCreate);
    private void NavigateToBrfList() => Nav.NavigateTo(AppRoutes.BrfList);
    private void NavigateToAnnouncements() => Nav.NavigateTo(AppRoutes.Announcements);

    public void Dispose()
    {
        _disposed = true;
        AuthProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
    }

    private sealed record DashboardStat(string Label, int Value);
}
