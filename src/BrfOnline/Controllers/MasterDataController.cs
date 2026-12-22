using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Routing;
using BrfOnline.Services.MasterData;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiMasterData)]
[Authorize(Policy = Permissions.MasterDataAccess)]
public sealed class MasterDataController(IMasterDataService service) : ApiControllerBase
{
    // Roles
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles([FromQuery] MasterDataQuery query, CancellationToken ct)
        => ToActionResult(await service.GetRolesAsync(query, ct));

    [HttpGet("roles/active")]
    public async Task<IActionResult> GetActiveRoles(CancellationToken ct)
        => ToActionResult(await service.GetActiveRolesAsync(ct));

    [HttpGet("roles/{id:guid}")]
    public async Task<IActionResult> GetRoleById(Guid id, CancellationToken ct)
        => ToActionResult(await service.GetRoleByIdAsync(id, ct));

    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole([FromBody] RoleUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.CreateRoleAsync(request, ct));

    [HttpPut("roles/{id:guid}")]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] RoleUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.UpdateRoleAsync(id, request, ct));

    [HttpDelete("roles/{id:guid}")]
    public async Task<IActionResult> DeleteRole(Guid id, CancellationToken ct)
    {
        var result = await service.DeleteRoleAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    // Departments
    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments([FromQuery] MasterDataQuery query, CancellationToken ct)
        => ToActionResult(await service.GetDepartmentsAsync(query, ct));

    [HttpGet("departments/active")]
    public async Task<IActionResult> GetActiveDepartments(CancellationToken ct)
        => ToActionResult(await service.GetActiveDepartmentsAsync(ct));

    [HttpGet("departments/{id:guid}")]
    public async Task<IActionResult> GetDepartmentById(Guid id, CancellationToken ct)
        => ToActionResult(await service.GetDepartmentByIdAsync(id, ct));

    [HttpPost("departments")]
    public async Task<IActionResult> CreateDepartment([FromBody] DepartmentUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.CreateDepartmentAsync(request, ct));

    [HttpPut("departments/{id:guid}")]
    public async Task<IActionResult> UpdateDepartment(Guid id, [FromBody] DepartmentUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.UpdateDepartmentAsync(id, request, ct));

    [HttpDelete("departments/{id:guid}")]
    public async Task<IActionResult> DeleteDepartment(Guid id, CancellationToken ct)
    {
        var result = await service.DeleteDepartmentAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    // Users
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] UserListQuery query, CancellationToken ct)
        => ToActionResult(await service.GetUsersAsync(query, ct));

    [HttpGet("users/{id:guid}")]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken ct)
        => ToActionResult(await service.GetUserByIdAsync(id, ct));

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken ct)
        => ToActionResult(await service.CreateUserAsync(request, ct));

    [HttpPut("users/{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
        => ToActionResult(await service.UpdateUserAsync(id, request, ct));

    [HttpDelete("users/{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct)
    {
        var result = await service.DeleteUserAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }
}
