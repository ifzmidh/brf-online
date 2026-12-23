using BrfOnline.Routing;
using BrfOnline.Services.Brf;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiLookups)]
[Authorize]
public sealed class LookupsController(BrfStore store) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetLookups(CancellationToken ct)
        => ToActionResult(await store.GetLookupsAsync(ct));
}
