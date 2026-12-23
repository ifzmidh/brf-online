using BrfOnline.Dtos;

namespace BrfOnline.Services.MasterData;

public interface IRolesService
{
    Task<ApiResult<PagedResult<RoleDto>>> GetRolesAsync(MasterDataQuery query, CancellationToken ct = default);
    Task<ApiResult<List<RoleDto>>> GetActiveRolesAsync(CancellationToken ct = default);
    Task<ApiResult<RoleDto>> GetRoleByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<RoleDto>> CreateRoleAsync(RoleUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<RoleDto>> UpdateRoleAsync(Guid id, RoleUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteRoleAsync(Guid id, CancellationToken ct = default);
}
