using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Routing;
using BrfOnline.Services.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiCriteria)]
public sealed class CriteriaController(BrfStore store) : ApiControllerBase
{
    [HttpGet]
    public IActionResult GetCriteria()
        => ToActionResult(store.GetCriteria());

    [HttpPut]
    [Authorize(Policy = Permissions.CriteriaManage)]
    public IActionResult SaveCriteria([FromBody] List<ScoreCriterion> payload)
        => ToActionResult(store.SaveCriteria(payload, CurrentActor));
}
