using BrfOnline.Models;

namespace BrfOnline.Services.Api;

public interface IBrfApiClient
{
    Task<ApiResult<LookupData>> GetLookupsAsync(CancellationToken ct = default);
    Task<ApiResult<BrfDashboardSummary>> GetDashboardSummaryAsync(CancellationToken ct = default);
    Task<ApiResult<PagedResult<Brf>>> GetBrfsAsync(BrfListQuery query, CancellationToken ct = default);
    Task<ApiResult<Brf>> GetBrfAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<Brf>> CreateBrfAsync(Brf brf, CancellationToken ct = default);
    Task<ApiResult<Brf>> UpdateBrfAsync(Guid id, Brf brf, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteBrfAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<Brf>> FinalizeBrfAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<Brf>> SaveConclusionAsync(Guid id, Conclusion conclusion, CancellationToken ct = default);
    Task<ApiResult<BrfScore?>> GetScoreAsync(Guid brfId, CancellationToken ct = default);
    Task<ApiResult<BrfScore>> SaveScoreAsync(Guid brfId, BrfScore score, CancellationToken ct = default);
    Task<ApiResult<List<ScoreCriterion>>> GetCriteriaAsync(CancellationToken ct = default);
    Task<ApiResult<List<ScoreCriterion>>> SaveCriteriaAsync(List<ScoreCriterion> criteria, CancellationToken ct = default);
    Task<ApiResult<List<RankingItem>>> GetRankingAsync(RankingQuery query, CancellationToken ct = default);
    Task<ApiResult<byte[]>> GetPdfAsync(Guid id, CancellationToken ct = default);
}
