// tests/CollisionAlert.Tests/Fakes/Doubles.cs
using System.Reflection;
using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Mapping;
using CollisionAlert.Application.Services;
using CollisionAlert.Domain;

namespace CollisionAlert.Tests.Fakes;

/// <summary>Установка закрытых свойств сущностей, которые в рабочей системе
/// заполняет EF Core.</summary>
internal static class Reflect
{
    public static void Set(object target, string property, object? value) =>
        target.GetType().GetProperty(property,
            BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.Instance)!.SetValue(target, value);
}

public sealed class FixedClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 11, 10, 9, 0, 0,
        TimeSpan.Zero);
}

public sealed class CountingUnitOfWork : IUnitOfWork
{
    public int Saves { get; private set; }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        Saves++;
        return Task.CompletedTask;
    }
}

/// <summary>Подписчик, запоминающий все публикации (замена SignalR в тестах
/// Observer).</summary>
public sealed class SpyNotifier : IAlarmNotifier
{
    public List<AlarmFeedItemDto> Registered { get; } = new();
    public List<AlarmFeedItemDto> Changed { get; } = new();

    public Task AlarmRegisteredAsync(AlarmFeedItemDto alarm,
        CancellationToken ct)
    {
        Registered.Add(alarm);
        return Task.CompletedTask;
    }

    public Task AlarmChangedAsync(AlarmFeedItemDto alarm, CancellationToken ct)
    {
        Changed.Add(alarm);
        return Task.CompletedTask;
    }
}

/// <summary>Канал оповещения: для служб из FailFor выбрасывает
/// исключение.</summary>
public sealed class FakeSender : IServiceNotificationSender
{
    public HashSet<short> FailFor { get; } = new();
    public List<short> Sent { get; } = new();

    public Task SendAsync(Incident incident, EmergencyService service,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (FailFor.Contains(service.Id))
            throw new IOException("Канал связи недоступен.");
        Sent.Add(service.Id);
        return Task.CompletedTask;
    }
}

public sealed class FakeHasher : IPasswordHasher
{
    public bool Verify(string password,
        string passwordHash) => passwordHash == "hash:" + password;
}

public sealed class FakeTokens : ITokenService
{
    public TokenResult Issue(Operator user) => new($"token-{user.Id}", 28800);
}

/// <summary>Хранилище в памяти. Заменяет базу данных и общее для всех
/// репозиториев.</summary>
public sealed class Store
{
    public List<District> Districts { get; } = new()
    {
        new() { Id = 1, Name = "Центральный" },
        new() { Id = 2, Name = "Советский" }
    };
    public List<Location> Locations { get; } = new();
    public List<Camera> Cameras { get; } = new();
    public List<Operator> Operators { get; } = new();
    public List<RejectReason> Reasons { get; } = new();
    public List<EmergencyService> Services { get; } = new();
    public List<DetectorModel> Models { get; } = new()
    {
        new() { Id = 1, Name = "YOLO11s + XGBoost", Version = "1.0.0",
            Threshold = 0.7m, WindowN = 8, RequiredK = 5 }
    };
    public List<Alarm> Alarms { get; } = new();
    public List<Incident> Incidents { get; } = new();
    public long NextAlarmId { get; set; } = 1;
    public long NextIncidentId { get; set; } = 1;
    public int NextCameraId { get; set; } = 1;

    public Store()
    {
        Locations.Add(new() { Id = 1, DistrictId = 1, District = Districts[0],
            Address = "пр. Победителей, 84", SpeedLimit = 60 });
        Locations.Add(new() { Id = 2, DistrictId = 2, District = Districts[1],
            Address = "ул. Я. Коласа, 12", SpeedLimit = 60 });
        AddCamera("К-021", 1);
        AddCamera("К-036", 2);
        var operatorRole = new Role { Id = 1, Code = RoleCodes.Operator,
            Name = "Оператор" };
        var adminRole = new Role { Id = 3, Code = RoleCodes.Admin,
            Name = "Администратор" };
        Operators.Add(new() { Id = 1, RoleId = 1, Role = operatorRole,
            LastName = "Баранова", FirstName = "Карина",
            Patronymic = "Николаевна", Login = "operator1",
            PasswordHash = "hash:secret" });
        Operators.Add(new() { Id = 2, RoleId = 1, Role = operatorRole,
            LastName = "Иванов", FirstName = "Пётр",
            Login = "operator2", PasswordHash = "hash:secret" });
        Operators.Add(new() { Id = 3, RoleId = 3, Role = adminRole,
            LastName = "Админов", FirstName = "Админ",
            Login = "admin", PasswordHash = "hash:secret", IsActive = false });
        string[] reasons = { "Затор", "Блики фар", "Тень", "Погода", "Другое" };
        for (short i = 0; i < reasons.Length; i++)
            Reasons.Add(new() { Id = (short)(i + 1), Name = reasons[i],
                Hotkey = (short)(reasons.Length - i) });
        Services.Add(new() { Id = 1, Name = "МЧС", Phone = "101" });
        Services.Add(new() { Id = 2, Name = "ГАИ", Phone = "102" });
        Services.Add(new() { Id = 3, Name = "Скорая медицинская помощь",
            Phone = "103" });
    }

    public Camera AddCamera(string code, int locationId)
    {
        var camera = Camera.Create(code, locationId,
            $"rtsp://10.20.1.{NextCameraId}", 1920, 1080, 25,
            new DateOnly(2026, 3, 11));
        Reflect.Set(camera, "Id", NextCameraId++);
        Reflect.Set(camera, "Location",
            Locations.First(l => l.Id == locationId));
        Cameras.Add(camera);
        return camera;
    }
}

public sealed class MemAlarms : IAlarmRepository
{
    private readonly Store _s;

    public MemAlarms(Store s) => _s = s;

    public Task<Alarm?> GetByIdAsync(long id, CancellationToken ct)
    {
        var alarm = _s.Alarms.FirstOrDefault(a => a.Id == id);
        if (alarm?.ReasonId is { } reasonId)
            Reflect.Set(alarm, "Reason",
                _s.Reasons.First(r => r.Id == reasonId));
        return Task.FromResult(alarm);
    }

    public Task<IReadOnlyList<Alarm>> GetFeedAsync(
        IReadOnlyCollection<AlarmStatus> statuses, int limit,
        CancellationToken ct)
    {
        IReadOnlyList<Alarm> feed = _s.Alarms
            .Where(a => statuses.Contains(a.Status))
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Take(limit).ToList();
        return Task.FromResult(feed);
    }

    public Task AddAsync(Alarm alarm, CancellationToken ct)
    {
        Reflect.Set(alarm, "Id", _s.NextAlarmId++);
        Reflect.Set(alarm, "Camera",
            _s.Cameras.First(c => c.Id == alarm.CameraId));
        if (alarm.ModelId is { } modelId)
            Reflect.Set(alarm, "Model", _s.Models.First(m => m.Id == modelId));
        if (alarm.Segment is { } segment)
            segment.AlarmId = alarm.Id;
        foreach (var p in alarm.Participants)
            p.AlarmId = alarm.Id;
        _s.Alarms.Add(alarm);
        return Task.CompletedTask;
    }
}

public sealed class MemCameras : ICameraRepository
{
    private readonly Store _s;

    public MemCameras(Store s) => _s = s;

    public Task<Camera?> GetByIdAsync(int id, CancellationToken ct) =>
        Task.FromResult(_s.Cameras.FirstOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<Camera>> GetListAsync(short? districtId,
        CameraStatus? status, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Camera>>(_s.Cameras
            .Where(c => (districtId is null
            || c.Location.DistrictId == districtId) && (status is null
            || c.Status == status))
            .OrderBy(c => c.Code).ToList());

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct) =>
        Task.FromResult(_s.Cameras.Any(c => c.Code == code));

    public Task<bool> LocationExistsAsync(int locationId,
        CancellationToken ct) =>
        Task.FromResult(_s.Locations.Any(l => l.Id == locationId));

    public Task AddAsync(Camera camera, CancellationToken ct)
    {
        Reflect.Set(camera, "Id", _s.NextCameraId++);
        Reflect.Set(camera, "Location",
            _s.Locations.First(l => l.Id == camera.LocationId));
        _s.Cameras.Add(camera);
        return Task.CompletedTask;
    }
}

public sealed class MemIncidents : IIncidentRepository
{
    private readonly Store _s;

    public MemIncidents(Store s) => _s = s;

    public Task<Incident?> GetByIdAsync(long id, CancellationToken ct) =>
        Task.FromResult(_s.Incidents.FirstOrDefault(i => i.Id == id));

    public Task<(IReadOnlyList<Incident> Items,
        int Total)> GetPageAsync(IncidentFilter filter, CancellationToken ct)
    {
        var query = _s.Incidents.AsEnumerable();
        if (filter.From is { } from) query = query.Where(i
            => i.OpenedAt >= from);
        if (filter.To is { } to) query = query.Where(i => i.OpenedAt <= to);
        if (filter.Status is not null && EnumNames
            .TryParse<IncidentStatus>(filter.Status, out var st))
            query = query.Where(i => i.Status == st);
        var list = query.OrderByDescending(i => i.OpenedAt).ToList();
        IReadOnlyList<Incident> page = list
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize).ToList();
        return Task.FromResult((page, list.Count));
    }

    public Task AddAsync(Incident incident, CancellationToken ct)
    {
        Reflect.Set(incident, "Id", _s.NextIncidentId++);
        _s.Incidents.Add(incident);
        return Task.CompletedTask;
    }
}

public sealed class MemOperators : IOperatorRepository
{
    private readonly Store _s;

    public MemOperators(Store s) => _s = s;

    public Task<Operator?> GetByLoginAsync(string login,
        CancellationToken ct) =>
        Task.FromResult(_s.Operators.FirstOrDefault(o => o.Login == login));
}

public sealed class MemDictionaries : IDictionaryRepository
{
    private readonly Store _s;

    public MemDictionaries(Store s) => _s = s;

    public Task<IReadOnlyList<District>> GetDistrictsAsync(
        CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<District>>(_s.Districts);

    public Task<IReadOnlyList<RejectReason>> GetRejectReasonsAsync(
        CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RejectReason>>(_s.Reasons);

    public Task<IReadOnlyList<EmergencyService>> GetServicesAsync(
        CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<EmergencyService>>(_s.Services);

    public Task<bool> ModelExistsAsync(short modelId, CancellationToken ct) =>
        Task.FromResult(_s.Models.Any(m => m.Id == modelId));
}

/// <summary>Готовый набор сервисов поверх хранилища в памяти. Создаётся заново
/// для каждого теста.</summary>
public sealed class Fixture
{
    public Store Store { get; } = new();
    public FixedClock Clock { get; } = new();
    public CountingUnitOfWork Uow { get; } = new();
    public SpyNotifier Notifier { get; } = new();
    public FakeSender Sender { get; } = new();
    public AlarmService Alarms { get; }
    public CameraService Cameras { get; }
    public IncidentService Incidents { get; }
    public AuthService Auth { get; }
    public DictionaryService Dictionaries { get; }

    public Fixture()
    {
        var alarms = new MemAlarms(Store);
        var cameras = new MemCameras(Store);
        var incidents = new MemIncidents(Store);
        var dictionaries = new MemDictionaries(Store);
        Alarms = new AlarmService(alarms, cameras, incidents, dictionaries,
            Uow, Notifier, Clock);
        Cameras = new CameraService(cameras, Uow);
        Incidents = new IncidentService(incidents, dictionaries, Sender, Uow,
            Clock);
        Auth = new AuthService(new MemOperators(Store), new FakeHasher(),
            new FakeTokens());
        Dictionaries = new DictionaryService(dictionaries);
    }

    /// <summary>Запрос регистрации тревоги, событие 20 с назад.</summary>
    public AlarmRegisterRequest Request(int cameraId = 1) =>
        CollisionRequest(Clock.UtcNow.AddSeconds(-20), cameraId);

    /// <summary>Регистрирует тревогу и возвращает её идентификатор.</summary>
    public async Task<long> RegisterAlarmAsync(int cameraId = 1)
    {
        var item = await Alarms.RegisterAsync(Request(cameraId), default);
        return item.Id;
    }

    /// <summary>Доводит тревогу до подтверждения и возвращает идентификатор
    /// инцидента.</summary>
    public async Task<long> OpenIncidentAsync(int operatorId = 1)
    {
        var alarmId = await RegisterAlarmAsync();
        await Alarms.TakeAsync(alarmId, operatorId, default);
        var incident = await Alarms.ConfirmAsync(alarmId, operatorId,
            new ConfirmRequest(true, 2, "Две полосы"), default);
        return incident.Id;
    }

    public static AlarmRegisterRequest CollisionRequest(DateTimeOffset eventAt,
        int cameraId = 1) => new(
        cameraId, 1, "collision", eventAt, 0.96m,
        new() { new ParticipantRequest(5, "car", 54, 0, 0.2f, 0.3f, 0.1f,
            0.1f) },
        new VideoSegmentRequest("alarms/1.mp4", eventAt.AddSeconds(-10),
            eventAt.AddSeconds(15), 15728640,
            new string('a', 64)));
}
