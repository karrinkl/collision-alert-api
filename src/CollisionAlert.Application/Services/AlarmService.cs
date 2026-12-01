using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Mapping;
using CollisionAlert.Domain;

namespace CollisionAlert.Application.Services;

/// <summary>ФТ-5..ФТ-12, ФТ-19: регистрация тревог, лента, карточка, взятие
/// в работу, подтверждение, отклонение и публикация изменений
/// подписчикам.</summary>
public sealed class AlarmService
{
    public const int FeedLimit = 50;

    private static readonly string[] VehicleClasses =
        { "car", "truck", "bus", "motorcycle" };

    private readonly IAlarmRepository _alarms;
    private readonly ICameraRepository _cameras;
    private readonly IIncidentRepository _incidents;
    private readonly IDictionaryRepository _dictionaries;
    private readonly IUnitOfWork _uow;
    private readonly IAlarmNotifier _notifier;
    private readonly IClock _clock;

    public AlarmService(IAlarmRepository alarms, ICameraRepository cameras,
        IIncidentRepository incidents, IDictionaryRepository dictionaries,
        IUnitOfWork uow, IAlarmNotifier notifier, IClock clock)
    {
        _alarms = alarms;
        _cameras = cameras;
        _incidents = incidents;
        _dictionaries = dictionaries;
        _uow = uow;
        _notifier = notifier;
        _clock = clock;
    }

    public async Task<AlarmFeedItemDto> RegisterAsync(
        AlarmRegisterRequest request, CancellationToken ct)
    {
        if (!EnumNames.TryParse<AlarmKind>(request.Kind, out var kind))
            throw new RequestValidationException(
                $"Неизвестный тип тревоги «{request.Kind}».");
        if (request.Participants is { } participants)
            foreach (var participant in participants)
                if (!VehicleClasses.Contains(participant.VehicleClass,
                        StringComparer.OrdinalIgnoreCase))
                    throw new RequestValidationException(
                        "Неизвестный класс транспортного средства " +
                        $"«{participant.VehicleClass}».");
        if (await _cameras.GetByIdAsync(request.CameraId, ct) is null)
            throw new NotFoundException("Камера", request.CameraId);
        if (request.ModelId is { } modelId &&
            !await _dictionaries.ModelExistsAsync(modelId, ct))
            throw new NotFoundException("Модель детектора", modelId);
        var domainParticipants = request.Participants?.Select(p =>
            new AlarmParticipant
            {
                TrackId = p.TrackId,
                VehicleClass = p.VehicleClass,
                SpeedBefore = p.SpeedBefore,
                SpeedAfter = p.SpeedAfter,
                X = p.X,
                Y = p.Y,
                Width = p.Width,
                Height = p.Height
            }).ToArray() ?? Array.Empty<AlarmParticipant>();
        VideoSegment? segment = null;
        if (request.Segment is { } segmentRequest)
            segment = new VideoSegment
            {
                ObjectKey = segmentRequest.ObjectKey,
                StartedAt = segmentRequest.StartedAt,
                EndedAt = segmentRequest.EndedAt,
                SizeBytes = segmentRequest.SizeBytes,
                Sha256 = segmentRequest.Sha256
            };
        var alarm = Alarm.Register(request.CameraId, request.ModelId, kind,
            request.EventAt, request.Probability, _clock.UtcNow,
            domainParticipants, segment);
        await _alarms.AddAsync(alarm, ct);
        await _uow.SaveChangesAsync(ct);
        var item = Mappers.MapToFeedItem(alarm);
        await _notifier.AlarmRegisteredAsync(item, ct);
        return item;
    }

    public async Task<IReadOnlyList<AlarmFeedItemDto>> GetFeedAsync(
        string? statuses, CancellationToken ct)
    {
        IReadOnlyCollection<AlarmStatus> filter;
        if (statuses is null)
        {
            filter = new[] { AlarmStatus.New, AlarmStatus.InProgress };
        }
        else
        {
            var parsed = new List<AlarmStatus>();
            foreach (var part in statuses.Split(',',
                         StringSplitOptions.RemoveEmptyEntries |
                         StringSplitOptions.TrimEntries))
            {
                if (!EnumNames.TryParse<AlarmStatus>(part, out var status))
                    throw new RequestValidationException(
                        $"Неизвестный статус тревоги «{part}».");
                parsed.Add(status);
            }
            filter = parsed;
        }
        var alarms = await _alarms.GetFeedAsync(filter, FeedLimit, ct);
        return alarms.Select(Mappers.MapToFeedItem).ToList();
    }

    public async Task<AlarmCardDto> GetAsync(long id, CancellationToken ct)
    {
        var alarm = await FindAsync(id, ct);
        return Mappers.MapToCard(alarm);
    }

    public async Task<AlarmCardDto> TakeAsync(long id, int operatorId,
        CancellationToken ct)
    {
        var alarm = await FindAsync(id, ct);
        alarm.Take(operatorId, _clock.UtcNow);
        await _uow.SaveChangesAsync(ct);
        await _notifier.AlarmChangedAsync(Mappers.MapToFeedItem(alarm), ct);
        return Mappers.MapToCard(alarm);
    }

    public async Task<IncidentDto> ConfirmAsync(long id, int operatorId,
        ConfirmRequest request, CancellationToken ct)
    {
        var alarm = await FindAsync(id, ct);
        alarm.Confirm(operatorId, _clock.UtcNow);
        var incident = Incident.Open(alarm.Id, operatorId, request.Injured,
            request.LanesBlocked, request.Comment, _clock.UtcNow);
        await _incidents.AddAsync(incident, ct);
        await _uow.SaveChangesAsync(ct);
        await _notifier.AlarmChangedAsync(Mappers.MapToFeedItem(alarm), ct);
        return Mappers.MapToIncident(incident);
    }

    public async Task<AlarmCardDto> RejectAsync(long id, int operatorId,
        RejectRequest request, CancellationToken ct)
    {
        var alarm = await FindAsync(id, ct);
        var reasons = await _dictionaries.GetRejectReasonsAsync(ct);
        var reason = reasons.FirstOrDefault(r => r.Id == request.ReasonId)
            ?? throw new NotFoundException("Причина отклонения",
                request.ReasonId);
        alarm.Reject(operatorId, request.ReasonId, _clock.UtcNow);
        await _uow.SaveChangesAsync(ct);
        await _notifier.AlarmChangedAsync(Mappers.MapToFeedItem(alarm), ct);
        return Mappers.MapToCard(alarm, reason.Name);
    }

    private async Task<Alarm> FindAsync(long id, CancellationToken ct) =>
        await _alarms.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Тревога", id);
}
