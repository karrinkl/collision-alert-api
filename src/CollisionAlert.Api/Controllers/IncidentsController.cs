using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollisionAlert.Api.Controllers;

/// <summary>UC-10..UC-13: журнал инцидентов, оповещение служб, закрытие
/// инцидента.</summary>
[Route("api/v1/incidents")]
public sealed class IncidentsController : ApiControllerBase
{
    private readonly IncidentService _incidents;

    public IncidentsController(IncidentService incidents) =>
        _incidents = incidents;

    [HttpGet]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<IncidentPage>> GetPage(
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        [FromQuery] string? status, [FromQuery] int page = 1,
        [FromQuery] int size = 20, CancellationToken ct = default) =>
        Ok(await _incidents.GetPageAsync(
            new IncidentFilter(from, to, status, page, size), ct));

    [HttpPost("{id:long}/notify")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<IncidentDto>> Notify(long id,
        NotifyRequest request, CancellationToken ct) =>
        Ok(await _incidents.NotifyAsync(id, request, ct));

    [HttpPost("{id:long}/close")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<IncidentDto>> Close(long id,
        CloseIncidentRequest request, CancellationToken ct) =>
        Ok(await _incidents.CloseAsync(id, request, ct));
}
