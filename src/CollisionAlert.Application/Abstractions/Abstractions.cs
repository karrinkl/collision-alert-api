using CollisionAlert.Application.Dtos;
using CollisionAlert.Domain;

namespace CollisionAlert.Application.Abstractions;

/// <summary>Часы приложения: позволяют подменять время в тестах.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

/// <summary>Фиксация изменений в хранилище.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>Проверка хеша пароля.</summary>
public interface IPasswordHasher
{
    bool Verify(string password, string passwordHash);
}

/// <summary>Выдача маркера доступа.</summary>
public interface ITokenService
{
    TokenResult Issue(Operator user);
}

/// <summary>Уведомитель подписчиков об изменениях тревог.</summary>
public interface IAlarmNotifier
{
    Task AlarmRegisteredAsync(AlarmFeedItemDto alarm, CancellationToken ct);

    Task AlarmChangedAsync(AlarmFeedItemDto alarm, CancellationToken ct);
}

/// <summary>Канал отправки оповещения экстренной службе.</summary>
public interface IServiceNotificationSender
{
    Task SendAsync(Incident incident, EmergencyService service,
        CancellationToken ct);
}

/// <summary>Хранилище тревог.</summary>
public interface IAlarmRepository
{
    Task<Alarm?> GetByIdAsync(long id, CancellationToken ct);

    Task<IReadOnlyList<Alarm>> GetFeedAsync(
        IReadOnlyCollection<AlarmStatus> statuses, int limit,
        CancellationToken ct);

    Task AddAsync(Alarm alarm, CancellationToken ct);
}

/// <summary>Хранилище камер.</summary>
public interface ICameraRepository
{
    Task<Camera?> GetByIdAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<Camera>> GetListAsync(short? districtId,
        CameraStatus? status, CancellationToken ct);

    Task<bool> CodeExistsAsync(string code, CancellationToken ct);

    Task<bool> LocationExistsAsync(int locationId, CancellationToken ct);

    Task AddAsync(Camera camera, CancellationToken ct);
}

/// <summary>Хранилище инцидентов.</summary>
public interface IIncidentRepository
{
    Task<Incident?> GetByIdAsync(long id, CancellationToken ct);

    Task<(IReadOnlyList<Incident> Items, int Total)> GetPageAsync(
        IncidentFilter filter, CancellationToken ct);

    Task AddAsync(Incident incident, CancellationToken ct);
}

/// <summary>Хранилище пользователей.</summary>
public interface IOperatorRepository
{
    Task<Operator?> GetByLoginAsync(string login, CancellationToken ct);
}

/// <summary>Хранилище справочников.</summary>
public interface IDictionaryRepository
{
    Task<IReadOnlyList<District>> GetDistrictsAsync(CancellationToken ct);

    Task<IReadOnlyList<RejectReason>> GetRejectReasonsAsync(
        CancellationToken ct);

    Task<IReadOnlyList<EmergencyService>> GetServicesAsync(
        CancellationToken ct);

    Task<bool> ModelExistsAsync(short modelId, CancellationToken ct);
}
