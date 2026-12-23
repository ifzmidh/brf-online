using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfModel = BrfOnline.Entities.Brf;

namespace BrfOnline.Services.Brf;

public interface IBrfApiClient
{
    Task<ApiResult<LookupData>> GetLookupsAsync(CancellationToken ct = default);
    Task<ApiResult<BrfDashboardSummary>> GetDashboardSummaryAsync(CancellationToken ct = default);
    Task<ApiResult<PagedResult<BrfModel>>> GetBrfsAsync(BrfListQuery query, CancellationToken ct = default);
    Task<ApiResult<BrfModel>> GetBrfAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<BrfModel>> CreateBrfAsync(BrfModel brf, CancellationToken ct = default);
    Task<ApiResult<BrfModel>> UpdateBrfAsync(Guid id, BrfModel brf, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteBrfAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<BrfModel>> FinalizeBrfAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<BrfModel>> SaveConclusionAsync(Guid id, Conclusion conclusion, CancellationToken ct = default);
    Task<ApiResult<BrfScore?>> GetScoreAsync(Guid brfId, CancellationToken ct = default);
    Task<ApiResult<BrfScore>> SaveScoreAsync(Guid brfId, BrfScore score, CancellationToken ct = default);
    Task<ApiResult<List<ScoreCriterion>>> GetCriteriaAsync(CancellationToken ct = default);
    Task<ApiResult<List<ScoreCriterion>>> SaveCriteriaAsync(List<ScoreCriterion> criteria, CancellationToken ct = default);
    Task<ApiResult<List<RankingItem>>> GetRankingAsync(RankingQuery query, CancellationToken ct = default);
    Task<ApiResult<byte[]>> GetPdfAsync(Guid id, CancellationToken ct = default);
}
