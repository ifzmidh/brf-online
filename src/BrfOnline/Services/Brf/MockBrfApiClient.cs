using BrfOnline.Auth;
using BrfOnline.Models;
using Microsoft.Extensions.DependencyInjection;

namespace BrfOnline.Services.Api;

/// <summary>
/// Scoped service adapter yang menghubungkan sesi pengguna aktif ke BrfStore server.
/// </summary>
public sealed class MockBrfApiClient : IBrfApiClient
{
    private readonly BrfStore _store;
    private readonly MockAuthenticationStateProvider _auth;

    [ActivatorUtilitiesConstructor]
    public MockBrfApiClient(BrfStore store, MockAuthenticationStateProvider auth)
    {
        _store = store;
        _auth = auth;
    }

    // Overload kompatibilitas untuk unit test terisolasi
    public MockBrfApiClient(HttpClient _, MockAuthenticationStateProvider auth)
        : this(new BrfStore(), auth)
    {
    }

    public Task<ApiResult<LookupData>> GetLookupsAsync(CancellationToken ct = default)
        => _store.GetLookupsAsync(ct);

    public Task<ApiResult<BrfDashboardSummary>> GetDashboardSummaryAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.GetDashboardSummary(_auth.CurrentUser));
    }

    public Task<ApiResult<PagedResult<Brf>>> GetBrfsAsync(BrfListQuery query, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.GetBrfs(query, _auth.CurrentUser));
    }

    public Task<ApiResult<Brf>> GetBrfAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.GetBrf(id, _auth.CurrentUser));
    }

    public Task<ApiResult<Brf>> CreateBrfAsync(Brf brf, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.CreateBrf(brf, _auth.CurrentUser));
    }

    public Task<ApiResult<Brf>> UpdateBrfAsync(Guid id, Brf brf, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.UpdateBrf(id, brf, _auth.CurrentUser));
    }

    public Task<ApiResult<bool>> DeleteBrfAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.DeleteBrf(id, _auth.CurrentUser));
    }

    public Task<ApiResult<Brf>> FinalizeBrfAsync(Guid id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.FinalizeBrf(id, _auth.CurrentUser));
    }

    public Task<ApiResult<Brf>> SaveConclusionAsync(Guid id, Conclusion conclusion, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.SaveConclusion(id, conclusion, _auth.CurrentUser));
    }

    public Task<ApiResult<BrfScore?>> GetScoreAsync(Guid brfId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.GetScore(brfId, _auth.CurrentUser));
    }

    public Task<ApiResult<BrfScore>> SaveScoreAsync(Guid brfId, BrfScore score, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.SaveScore(brfId, score, _auth.CurrentUser));
    }

    public Task<ApiResult<List<ScoreCriterion>>> GetCriteriaAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.GetCriteria());
    }

    public Task<ApiResult<List<ScoreCriterion>>> SaveCriteriaAsync(List<ScoreCriterion> criteria, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.SaveCriteria(criteria, _auth.CurrentUser));
    }

    public Task<ApiResult<List<RankingItem>>> GetRankingAsync(RankingQuery query, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_store.GetRanking(query, _auth.CurrentUser));
    }

    public Task<ApiResult<byte[]>> GetPdfAsync(Guid id, CancellationToken ct = default)
        => _store.GetPdfAsync(id, _auth.CurrentUser, ct);
}
