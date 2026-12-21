using BrfOnline.Auth;
using BrfOnline.Models;
using BrfOnline.Routing;
using BrfOnline.Services.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiBrf)]
public sealed class BrfController(BrfStore store) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = "BrfReadAny")]
    public IActionResult GetAll([FromQuery] BrfListQuery query)
        => ToActionResult(store.GetBrfs(query, CurrentActor));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "BrfReadAny")]
    public IActionResult GetById(Guid id)
        => ToActionResult(store.GetBrf(id, CurrentActor));

    [HttpPost]
    [Authorize(Policy = Permissions.BrfCreate)]
    public IActionResult Create([FromBody] Brf payload)
        => ToActionResult(store.CreateBrf(payload, CurrentActor));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.BrfEditOwn)]
    public IActionResult Update(Guid id, [FromBody] Brf payload)
        => ToActionResult(store.UpdateBrf(id, payload, CurrentActor));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.BrfDeleteOwn)]
    public IActionResult Delete(Guid id)
    {
        var result = store.DeleteBrf(id, CurrentActor);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    [HttpPost("{id:guid}/finalize")]
    [Authorize(Policy = Permissions.BrfFinalize)]
    public IActionResult Finalize(Guid id)
        => ToActionResult(store.FinalizeBrf(id, CurrentActor));

    [HttpPut("{id:guid}/conclusion")]
    [Authorize(Policy = Permissions.ConclusionWrite)]
    public IActionResult SaveConclusion(Guid id, [FromBody] Conclusion payload)
        => ToActionResult(store.SaveConclusion(id, payload, CurrentActor));

    [HttpGet("{id:guid}/pdf")]
    [Authorize(Policy = Permissions.PdfExport)]
    public async Task<IActionResult> ExportPdf(Guid id, CancellationToken ct)
    {
        var pdfRes = await store.GetPdfAsync(id, CurrentActor, ct);
        if (!pdfRes.IsSuccess || pdfRes.Data is null)
        {
            return ToActionResult(pdfRes);
        }

        var brfRes = store.GetBrf(id, CurrentActor);
        var docNumber = brfRes.Data?.DocumentNumber;
        var fileName = string.IsNullOrWhiteSpace(docNumber)
            ? $"BRF-Draft-{id.ToString()[..8]}.pdf"
            : $"{docNumber.Replace('/', '-')}.pdf";

        return File(pdfRes.Data, "application/pdf", fileName);
    }
}
