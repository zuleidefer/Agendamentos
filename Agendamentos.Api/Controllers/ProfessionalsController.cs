using Agendamentos.Application.Common;
using Agendamentos.Application.Features.Professionals;
using Microsoft.AspNetCore.Mvc;

namespace Agendamentos.Api.Controllers;

[ApiController]
[Route("api/professionals")]
public class ProfessionalsController(IProfessionalAppService appService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ProfessionalResponse>> Create(
        CreateProfessionalRequest request, CancellationToken ct)
    {
        var created = await appService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProfessionalResponse>>> List(
        int page = 1, int pageSize = 10, bool onlyActive = false, CancellationToken ct = default) =>
        Ok(await appService.ListAsync(page, pageSize, onlyActive, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProfessionalResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await appService.GetByIdAsync(id, ct));

    [HttpPatch("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await appService.DeactivateAsync(id, ct);
        return NoContent();
    }
}