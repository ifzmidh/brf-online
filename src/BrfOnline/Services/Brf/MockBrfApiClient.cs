using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using Microsoft.Extensions.DependencyInjection;
using BrfModel = BrfOnline.Entities.Brf;

namespace BrfOnline.Services.Brf;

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
        => !_auth.IsAuthenticated
            ? Task.FromResult(ApiResult<LookupData>.Failure(401, "Autentikasi diperlukan."))
            : _store.GetLookupsAsync(ct);

    public Task<ApiResult<BrfDashboardSummary>> GetDashboardSummaryAsync(CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.GetDashboardSummary(user), ct);

    public Task<ApiResult<PagedResult<BrfModel>>> GetBrfsAsync(BrfListQuery query, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.GetBrfs(query, user), ct);

    public Task<ApiResult<BrfModel>> GetBrfAsync(Guid id, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.GetBrf(id, user), ct);

    public Task<ApiResult<BrfModel>> CreateBrfAsync(BrfModel brf, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.CreateBrf(brf, user), ct);

    public Task<ApiResult<BrfModel>> UpdateBrfAsync(Guid id, BrfModel brf, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.UpdateBrf(id, brf, user), ct);

    public Task<ApiResult<bool>> DeleteBrfAsync(Guid id, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.DeleteBrf(id, user), ct);

    public Task<ApiResult<BrfModel>> FinalizeBrfAsync(Guid id, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.FinalizeBrf(id, user), ct);

    public Task<ApiResult<BrfModel>> SaveConclusionAsync(Guid id, Conclusion conclusion, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.SaveConclusion(id, conclusion, user), ct);

    public Task<ApiResult<BrfScore?>> GetScoreAsync(Guid brfId, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.GetScore(brfId, user), ct);

    public Task<ApiResult<BrfScore>> SaveScoreAsync(Guid brfId, BrfScore score, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.SaveScore(brfId, score, user), ct);

    public Task<ApiResult<List<ScoreCriterion>>> GetCriteriaAsync(CancellationToken ct = default)
        => ExecuteAuthenticated(_ => _store.GetCriteria(), ct);

    public Task<ApiResult<List<ScoreCriterion>>> SaveCriteriaAsync(List<ScoreCriterion> criteria, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.SaveCriteria(criteria, user), ct);

    public Task<ApiResult<List<RankingItem>>> GetRankingAsync(RankingQuery query, CancellationToken ct = default)
        => ExecuteAuthenticated(user => _store.GetRanking(query, user), ct);

    public Task<ApiResult<byte[]>> GetPdfAsync(Guid id, CancellationToken ct = default)
        => !_auth.IsAuthenticated
            ? Task.FromResult(ApiResult<byte[]>.Failure(401, "Autentikasi diperlukan."))
            : _store.GetPdfAsync(id, _auth.CurrentUser, ct);

    private Task<ApiResult<T>> ExecuteAuthenticated<T>(Func<MockUser, ApiResult<T>> action, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_auth.IsAuthenticated
            ? action(_auth.CurrentUser)
            : ApiResult<T>.Failure(401, "Autentikasi diperlukan."));
    }
}
