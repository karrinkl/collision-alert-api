using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollisionAlert.Api.Controllers;

/// <summary>UC-4..UC-9: регистрация тревог, лента, карточка и решения
/// оператора.</summary>
[Route("api/v1/alarms")]
public sealed class AlarmsController : ApiControllerBase
{
    private readonly AlarmService _alarms;

    public AlarmsController(AlarmService alarms) => _alarms = alarms;

    [HttpPost]
    [Authorize(Roles = Roles.Service)]
    public async Task<ActionResult<AlarmFeedItemDto>> Register(
        AlarmRegisterRequest request, CancellationToken ct)
    {
        var item = await _alarms.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { alarmId = item.Id }, item);
    }

    [HttpGet]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<IReadOnlyList<AlarmFeedItemDto>>> GetFeed(
        [FromQuery] string? status, CancellationToken ct) =>
        Ok(await _alarms.GetFeedAsync(status, ct));

    [HttpGet("{alarmId:long}")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<AlarmCardDto>> Get(long alarmId,
        CancellationToken ct) => Ok(await _alarms.GetAsync(alarmId, ct));

    [HttpPost("{alarmId:long}/take")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<AlarmCardDto>> Take(long alarmId,
        CancellationToken ct) =>
        Ok(await _alarms.TakeAsync(alarmId, OperatorId(), ct));

    [HttpPost("{alarmId:long}/confirm")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<IncidentDto>> Confirm(long alarmId,
        ConfirmRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created,
            await _alarms.ConfirmAsync(alarmId, OperatorId(), request, ct));

    [HttpPost("{alarmId:long}/reject")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<AlarmCardDto>> Reject(long alarmId,
        RejectRequest request, CancellationToken ct) =>
        Ok(await _alarms.RejectAsync(alarmId, OperatorId(), request, ct));

    private int OperatorId() =>
        int.Parse(User.FindFirst("sub")!.Value);
}
