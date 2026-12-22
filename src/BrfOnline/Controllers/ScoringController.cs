using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Routing;
using BrfOnline.Services.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiScoring)]
public sealed class ScoringController(BrfStore store) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = "BrfReadAny")]
    public IActionResult GetScore(Guid brfId)
        => ToActionResult(store.GetScore(brfId, CurrentActor));

    [HttpPut]
    [Authorize(Policy = Permissions.ScoreWrite)]
    public IActionResult SaveScore(Guid brfId, [FromBody] BrfScore payload)
        => ToActionResult(store.SaveScore(brfId, payload, CurrentActor));
}
