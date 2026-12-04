using Agendamentos.Application.Common;
using Agendamentos.Application.Features.Appointments;
using Agendamentos.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Agendamentos.Api.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController(IAppointmentAppService appService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<AppointmentResponse>> Create(
        CreateAppointmentRequest request, CancellationToken ct)
    {
        var created = await appService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await appService.GetByIdAsync(id, ct));

    [HttpGet]
    public async Task<ActionResult<PagedResult<AppointmentResponse>>> List(
        Guid? customerId, Guid? professionalId, AppointmentStatus? status,
        int page = 1, int pageSize = 10, CancellationToken ct = default) =>
        Ok(await appService.ListAsync(customerId, professionalId, status, page, pageSize, ct));

    // PROVISÓRIO: quando fizermos o JWT, "isAdmin" vem do token, nunca do cliente
    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, bool asAdmin = false, CancellationToken ct = default)
    {
        await appService.CancelAsync(id, asAdmin, ct);
        return NoContent();
    }
}