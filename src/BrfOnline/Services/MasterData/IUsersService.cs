using BrfOnline.Dtos;

namespace BrfOnline.Services.MasterData;

public interface IUsersService
{
    Task<ApiResult<PagedResult<UserDto>>> GetUsersAsync(UserListQuery query, CancellationToken ct = default);
    Task<ApiResult<UserDto>> GetUserByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<UserDto>> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<ApiResult<UserDto>> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteUserAsync(Guid id, CancellationToken ct = default);
}
