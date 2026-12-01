using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollisionAlert.Api.Controllers;

/// <summary>Справочники интерфейса.</summary>
[Route("api/v1/dictionaries")]
public sealed class DictionariesController : ApiControllerBase
{
    private readonly DictionaryService _dictionaries;

    public DictionariesController(DictionaryService dictionaries) =>
        _dictionaries = dictionaries;

    [HttpGet]
    [Authorize(Roles = Roles.Staff)]
    public async Task<ActionResult<DictionariesDto>> Get(
        CancellationToken ct) => Ok(await _dictionaries.GetAsync(ct));
}
