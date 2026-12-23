using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Routing;
using BrfOnline.Services.Announcements;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiAnnouncements)]
public sealed class AnnouncementsController(IAnnouncementsService service) : ApiControllerBase
{
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetAll([FromQuery] AnnouncementQuery query, CancellationToken ct)
        => ToActionResult(await service.GetAnnouncementsAsync(query, ct));

    [HttpGet("active")]
    [Authorize]
    public async Task<IActionResult> GetActive([FromQuery] int take = 5, CancellationToken ct = default)
        => ToActionResult(await service.GetActiveAnnouncementsAsync(take, ct));

    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => ToActionResult(await service.GetAnnouncementByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = Permissions.AnnouncementManage)]
    public async Task<IActionResult> Create([FromBody] AnnouncementUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.CreateAnnouncementAsync(request, CurrentActor.Name, ct));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.AnnouncementManage)]
    public async Task<IActionResult> Update(Guid id, [FromBody] AnnouncementUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.UpdateAnnouncementAsync(id, request, ct));

    [HttpPatch("{id:guid}/pin")]
    [Authorize(Policy = Permissions.AnnouncementManage)]
    public async Task<IActionResult> TogglePin(Guid id, CancellationToken ct)
        => ToActionResult(await service.TogglePinAsync(id, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.AnnouncementManage)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await service.DeleteAnnouncementAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }
}
