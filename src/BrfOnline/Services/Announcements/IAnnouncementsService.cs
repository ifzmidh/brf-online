using BrfOnline.Dtos;

namespace BrfOnline.Services.Announcements;

public interface IAnnouncementsService
{
    Task<ApiResult<PagedResult<AnnouncementDto>>> GetAnnouncementsAsync(AnnouncementQuery query, CancellationToken ct = default);
    Task<ApiResult<List<AnnouncementDto>>> GetActiveAnnouncementsAsync(int take = 5, CancellationToken ct = default);
    Task<ApiResult<AnnouncementDto>> GetAnnouncementByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<AnnouncementDto>> CreateAnnouncementAsync(AnnouncementUpsertRequest request, string actorName, CancellationToken ct = default);
    Task<ApiResult<AnnouncementDto>> UpdateAnnouncementAsync(Guid id, AnnouncementUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<AnnouncementDto>> TogglePinAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteAnnouncementAsync(Guid id, CancellationToken ct = default);
}
