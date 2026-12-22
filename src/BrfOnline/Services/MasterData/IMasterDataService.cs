using BrfOnline.Models;

namespace BrfOnline.Services.MasterData;

public interface IMasterDataService
{
    // Roles
    Task<ApiResult<PagedResult<RoleDto>>> GetRolesAsync(MasterDataQuery query, CancellationToken ct = default);
    Task<ApiResult<List<RoleDto>>> GetActiveRolesAsync(CancellationToken ct = default);
    Task<ApiResult<RoleDto>> GetRoleByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<RoleDto>> CreateRoleAsync(RoleUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<RoleDto>> UpdateRoleAsync(Guid id, RoleUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteRoleAsync(Guid id, CancellationToken ct = default);

    // Departments
    Task<ApiResult<PagedResult<DepartmentDto>>> GetDepartmentsAsync(MasterDataQuery query, CancellationToken ct = default);
    Task<ApiResult<List<DepartmentDto>>> GetActiveDepartmentsAsync(CancellationToken ct = default);
    Task<ApiResult<DepartmentDto>> GetDepartmentByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<DepartmentDto>> CreateDepartmentAsync(DepartmentUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<DepartmentDto>> UpdateDepartmentAsync(Guid id, DepartmentUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteDepartmentAsync(Guid id, CancellationToken ct = default);

    // Users
    Task<ApiResult<PagedResult<UserDto>>> GetUsersAsync(UserListQuery query, CancellationToken ct = default);
    Task<ApiResult<UserDto>> GetUserByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<UserDto>> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<ApiResult<UserDto>> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteUserAsync(Guid id, CancellationToken ct = default);
}
