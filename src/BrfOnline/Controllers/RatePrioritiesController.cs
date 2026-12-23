using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Routing;
using BrfOnline.Services.RatePriorities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiRatePriorities)]
public sealed class RatePrioritiesController(IRatePrioritiesService service) : ApiControllerBase
{
    // Question Rate Priorities
    [HttpGet("questions")]
    [Authorize]
    public async Task<IActionResult> GetQuestions([FromQuery] MasterDataQuery query, CancellationToken ct)
        => ToActionResult(await service.GetQuestionRatePrioritiesAsync(query, ct));

    [HttpGet("questions/active")]
    [Authorize]
    public async Task<IActionResult> GetActiveQuestions(CancellationToken ct)
        => ToActionResult(await service.GetActiveQuestionRatePrioritiesAsync(ct));

    [HttpGet("questions/{id:guid}")]
    [Authorize]
    public async Task<IActionResult> GetQuestionById(Guid id, CancellationToken ct)
        => ToActionResult(await service.GetQuestionRatePriorityByIdAsync(id, ct));

    [HttpPost("questions")]
    [Authorize(Policy = Permissions.CriteriaManage)]
    public async Task<IActionResult> CreateQuestion([FromBody] QuestionRatePriorityUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.CreateQuestionRatePriorityAsync(request, ct));

    [HttpPut("questions/{id:guid}")]
    [Authorize(Policy = Permissions.CriteriaManage)]
    public async Task<IActionResult> UpdateQuestion(Guid id, [FromBody] QuestionRatePriorityUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.UpdateQuestionRatePriorityAsync(id, request, ct));

    [HttpDelete("questions/{id:guid}")]
    [Authorize(Policy = Permissions.CriteriaManage)]
    public async Task<IActionResult> DeleteQuestion(Guid id, CancellationToken ct)
    {
        var result = await service.DeleteQuestionRatePriorityAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    // Rate Priorities
    [HttpGet]
    [Authorize(Policy = "BrfReadAny")]
    public async Task<IActionResult> GetRatePriorities([FromQuery] RatePriorityListQuery query, CancellationToken ct)
        => ToActionResult(await service.GetRatePrioritiesAsync(query, ct));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "BrfReadAny")]
    public async Task<IActionResult> GetRatePriorityById(Guid id, CancellationToken ct)
        => ToActionResult(await service.GetRatePriorityByIdAsync(id, ct));

    [HttpGet("brf/{brfId:guid}")]
    [Authorize(Policy = "BrfReadAny")]
    public async Task<IActionResult> GetByBrf(Guid brfId, CancellationToken ct)
        => ToActionResult(await service.GetRatePrioritiesByBrfAsync(brfId, ct));

    [HttpPut]
    [Authorize(Policy = Permissions.ScoreWrite)]
    public async Task<IActionResult> UpsertRatePriority([FromBody] RatePriorityUpsertRequest request, CancellationToken ct)
        => ToActionResult(await service.UpsertRatePriorityAsync(request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.ScoreWrite)]
    public async Task<IActionResult> DeleteRatePriority(Guid id, CancellationToken ct)
    {
        var result = await service.DeleteRatePriorityAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }
}
