using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Mapping;
using CollisionAlert.Domain;

namespace CollisionAlert.Application.Services;

/// <summary>ФТ-3, ФТ-4: список камер с фильтрами и добавление камеры.</summary>
public sealed class CameraService
{
    private readonly ICameraRepository _cameras;
    private readonly IUnitOfWork _uow;

    public CameraService(ICameraRepository cameras, IUnitOfWork uow)
    {
        _cameras = cameras;
        _uow = uow;
    }

    public async Task<IReadOnlyList<CameraListItemDto>> GetListAsync(
        short? districtId, string? status, CancellationToken ct)
    {
        CameraStatus? statusFilter = null;
        if (status is not null)
        {
            if (!EnumNames.TryParse<CameraStatus>(status, out var parsed))
                throw new RequestValidationException(
                    $"Неизвестный статус камеры «{status}».");
            statusFilter = parsed;
        }
        var cameras = await _cameras.GetListAsync(districtId, statusFilter, ct);
        return cameras.Select(Mappers.MapToListItem).ToList();
    }

    public async Task<CameraListItemDto> CreateAsync(
        CameraCreateRequest request, CancellationToken ct)
    {
        if (!await _cameras.LocationExistsAsync(request.LocationId, ct))
            throw new NotFoundException("Место установки камеры",
                request.LocationId);
        var code = request.Code.Trim();
        if (await _cameras.CodeExistsAsync(code, ct))
            throw new ConflictException(
                $"Камера с кодом «{code}» уже существует.");
        var camera = Camera.Create(code, request.LocationId,
            request.StreamUrl, request.Width, request.Height, request.Fps,
            request.InstalledOn);
        await _cameras.AddAsync(camera, ct);
        await _uow.SaveChangesAsync(ct);
        return Mappers.MapToListItem(camera);
    }
}
