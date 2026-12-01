using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Mapping;
using CollisionAlert.Domain;

namespace CollisionAlert.Application.Services;

/// <summary>ФТ-13..ФТ-15: оповещение служб, закрытие инцидента и журнал
/// инцидентов.</summary>
public sealed class IncidentService
{
    public const int MaxPageSize = 100;

    private readonly IIncidentRepository _incidents;
    private readonly IDictionaryRepository _dictionaries;
    private readonly IServiceNotificationSender _sender;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public IncidentService(IIncidentRepository incidents,
        IDictionaryRepository dictionaries, IServiceNotificationSender sender,
        IUnitOfWork uow, IClock clock)
    {
        _incidents = incidents;
        _dictionaries = dictionaries;
        _sender = sender;
        _uow = uow;
        _clock = clock;
    }

    public async Task<IncidentDto> NotifyAsync(long id, NotifyRequest request,
        CancellationToken ct)
    {
        var incident = await FindAsync(id, ct);
        var services = await _dictionaries.GetServicesAsync(ct);
        foreach (var serviceId in request.ServiceIds.Distinct())
        {
            var service = services.FirstOrDefault(s => s.Id == serviceId)
                ?? throw new NotFoundException("Экстренная служба", serviceId);
            try
            {
                await _sender.SendAsync(incident, service, ct);
                incident.AddNotification(service, _clock.UtcNow);
            }
            catch (IOException)
            {
                incident.AddNotification(service, _clock.UtcNow);
                incident.MarkNotificationFailed(service);
            }
        }
        await _uow.SaveChangesAsync(ct);
        return Mappers.MapToIncident(incident);
    }

    public async Task<IncidentDto> CloseAsync(long id,
        CloseIncidentRequest request, CancellationToken ct)
    {
        var incident = await FindAsync(id, ct);
        incident.Close(_clock.UtcNow, request.Comment);
        await _uow.SaveChangesAsync(ct);
        return Mappers.MapToIncident(incident);
    }

    public async Task<IncidentPage> GetPageAsync(IncidentFilter filter,
        CancellationToken ct)
    {
        if (filter.Status is not null &&
            !EnumNames.TryParse<IncidentStatus>(filter.Status, out _))
            throw new RequestValidationException(
                $"Неизвестный статус инцидента «{filter.Status}».");
        if (filter.From is { } from && filter.To is { } to && from > to)
            throw new RequestValidationException(
                "Начало периода не может быть позже конца периода.");
        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);
        var (items, total) =
            await _incidents.GetPageAsync(
                filter with { Page = page, PageSize = pageSize }, ct);
        return new IncidentPage(items.Select(Mappers.MapToIncident).ToList(),
            total, page, pageSize);
    }

    private async Task<Incident> FindAsync(long id, CancellationToken ct) =>
        await _incidents.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Инцидент", id);
}
