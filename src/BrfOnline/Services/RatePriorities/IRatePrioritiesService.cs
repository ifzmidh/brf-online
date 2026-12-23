using BrfOnline.Dtos;

namespace BrfOnline.Services.RatePriorities;

public interface IRatePrioritiesService
{
    // Question Rate Priorities
    Task<ApiResult<PagedResult<QuestionRatePriorityDto>>> GetQuestionRatePrioritiesAsync(MasterDataQuery query, CancellationToken ct = default);
    Task<ApiResult<List<QuestionRatePriorityDto>>> GetActiveQuestionRatePrioritiesAsync(CancellationToken ct = default);
    Task<ApiResult<QuestionRatePriorityDto>> GetQuestionRatePriorityByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<QuestionRatePriorityDto>> CreateQuestionRatePriorityAsync(QuestionRatePriorityUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<QuestionRatePriorityDto>> UpdateQuestionRatePriorityAsync(Guid id, QuestionRatePriorityUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteQuestionRatePriorityAsync(Guid id, CancellationToken ct = default);

    // Rate Priorities
    Task<ApiResult<PagedResult<RatePriorityDto>>> GetRatePrioritiesAsync(RatePriorityListQuery query, CancellationToken ct = default);
    Task<ApiResult<RatePriorityDto>> GetRatePriorityByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<List<RatePriorityDto>>> GetRatePrioritiesByBrfAsync(Guid brfId, CancellationToken ct = default);
    Task<ApiResult<RatePriorityDto>> UpsertRatePriorityAsync(RatePriorityUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteRatePriorityAsync(Guid id, CancellationToken ct = default);
}
