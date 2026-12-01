using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollisionAlert.Api.Controllers;

/// <summary>UC-2, UC-3: список камер и добавление камеры.</summary>
[Route("api/v1/cameras")]
public sealed class CamerasController : ApiControllerBase
{
    private readonly CameraService _cameras;

    public CamerasController(CameraService cameras) => _cameras = cameras;

    [HttpGet]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<IReadOnlyList<CameraListItemDto>>> GetList(
        [FromQuery] short? districtId, [FromQuery] string? status,
        CancellationToken ct) =>
        Ok(await _cameras.GetListAsync(districtId, status, ct));

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CameraListItemDto>> Create(
        CameraCreateRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created,
            await _cameras.CreateAsync(request, ct));
}
