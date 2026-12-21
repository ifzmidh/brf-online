using BrfOnline.Routing;
using BrfOnline.Services.Api;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiLookups)]
public sealed class LookupsController(BrfStore store) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetLookups(CancellationToken ct)
        => ToActionResult(await store.GetLookupsAsync(ct));
}
