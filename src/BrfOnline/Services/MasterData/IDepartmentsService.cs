using BrfOnline.Dtos;

namespace BrfOnline.Services.MasterData;

public interface IDepartmentsService
{
    Task<ApiResult<PagedResult<DepartmentDto>>> GetDepartmentsAsync(MasterDataQuery query, CancellationToken ct = default);
    Task<ApiResult<List<DepartmentDto>>> GetActiveDepartmentsAsync(CancellationToken ct = default);
    Task<ApiResult<DepartmentDto>> GetDepartmentByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApiResult<DepartmentDto>> CreateDepartmentAsync(DepartmentUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<DepartmentDto>> UpdateDepartmentAsync(Guid id, DepartmentUpsertRequest request, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteDepartmentAsync(Guid id, CancellationToken ct = default);
}
