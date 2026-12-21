using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Routing;
using BrfOnline.Services.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiRanking)]
public sealed class RankingController(BrfStore store) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.RankingRead)]
    public IActionResult GetRanking([FromQuery] RankingQuery query)
        => ToActionResult(store.GetRanking(query, CurrentActor));
}
