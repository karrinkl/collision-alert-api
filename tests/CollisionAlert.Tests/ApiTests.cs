// tests/CollisionAlert.Tests/ApiTests.cs
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using CollisionAlert.Api;
using CollisionAlert.Api.Controllers;
using CollisionAlert.Api.Hubs;
using CollisionAlert.Api.Middleware;
using CollisionAlert.Application;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Services;
using CollisionAlert.Domain;
using CollisionAlert.Tests.Fakes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CollisionAlert.Tests;

/// <summary>ФТ-18: единый формат ошибок и соответствие исключений кодам
/// HTTP.</summary>
public class GlobalExceptionHandlerTests
{
    private static async Task<(int Status, JsonElement Body)> HandleAsync(
        Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/alarms/1/take";
        context.Response.Body = new MemoryStream();
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance);
        var handled = await handler.TryHandleAsync(context, exception, default);
        Assert.True(handled);
        context.Response.Body.Position = 0;
        using var document =
            await JsonDocument.ParseAsync(context.Response.Body);
        return (context.Response.StatusCode, document.RootElement.Clone());
    }

    public static IEnumerable<object[]> Mapping() => new[]
    {
        new object[] { new NotFoundException("Тревога", 1), 404 },
        new object[] { new RequestValidationException("x"), 400 },
        new object[] { new DomainValidationException("x"), 400 },
        new object[] { new UnauthorizedAppException("x"), 401 },
        new object[] { new AlarmOwnershipException(), 403 },
        new object[] { new ConflictException("x"), 409 },
        new object[] { new ConcurrencyConflictException(), 409 },
        new object[] { new InvalidAlarmTransitionException(AlarmStatus.New,
            "Confirm"), 409 },
        new object[] { new IncidentStateException("x"), 409 }
    };

    [Theory]
    [MemberData(nameof(Mapping))]
    public async Task Exception_IsMappedToExpectedStatusCode(
        Exception exception, int expected)
    {
        var (status, body) = await HandleAsync(exception);
        Assert.Equal(expected, status);
        Assert.Equal(expected, body.GetProperty("status").GetInt32());
        Assert.Equal("/api/v1/alarms/1/take",
            body.GetProperty("instance").GetString());
        Assert.Equal(exception.Message, body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnexpectedException_Returns500WithoutDetails()
    {
        var error = new InvalidOperationException("секретные сведения");
        var (status, body) = await HandleAsync(error);
        Assert.Equal(500, status);
        Assert.Equal("Внутренняя ошибка сервера",
            body.GetProperty("title").GetString());
        Assert.False(body.TryGetProperty("detail", out _));
    }
}

/// <summary>ФТ-17: разграничение доступа по ролям задано атрибутами
/// контроллеров.</summary>
public class AuthorizationTests
{
    public static IEnumerable<object[]> Rules() => new[]
    {
        new object[] { typeof(AuthController), "Login", "" },
        new object[] { typeof(CamerasController), "GetList", Roles.Staff },
        new object[] { typeof(CamerasController), "Create", "admin" },
        new object[] { typeof(AlarmsController), "Register", "service" },
        new object[] { typeof(AlarmsController), "GetFeed", Roles.Staff },
        new object[] { typeof(AlarmsController), "Get", Roles.Staff },
        new object[] { typeof(AlarmsController), "Take", Roles.Staff },
        new object[] { typeof(AlarmsController), "Confirm", Roles.Staff },
        new object[] { typeof(AlarmsController), "Reject", Roles.Staff },
        new object[] { typeof(IncidentsController), "GetPage", Roles.Staff },
        new object[] { typeof(IncidentsController), "Notify", Roles.Staff },
        new object[] { typeof(IncidentsController), "Close", Roles.Staff },
        new object[] { typeof(DictionariesController), "Get", Roles.Staff }
    };

    [Theory]
    [MemberData(nameof(Rules))]
    public void Endpoint_RequiresExpectedRoles(Type controller, string action,
        string roles)
    {
        var method = controller.GetMethod(action)!;
        var attribute = method.GetCustomAttribute<AuthorizeAttribute>()
            ?? controller.GetCustomAttribute<AuthorizeAttribute>();
        if (roles == "")
        {
            Assert.NotNull(
                method.GetCustomAttribute<AllowAnonymousAttribute>());
            return;
        }
        Assert.NotNull(attribute);
        Assert.Equal(roles, attribute!.Roles);
    }

    [Fact]
    public void StaffRoles_ContainOperatorShiftLeadAndAdminButNotService()
    {
        var roles = Roles.Staff.Split(',');
        Assert.Equal(new[] { "operator", "shift_lead", "admin" }, roles);
        Assert.False(roles.Contains("service"));
    }

    [Fact]
    public void AlarmHub_IsAvailableOnlyToStaff() =>
        Assert.Equal(Roles.Staff,
            typeof(AlarmHub).GetCustomAttribute<AuthorizeAttribute>()!.Roles);
}

/// <summary>Контроллеры: вызов сервисов и коды успешных ответов
/// (UC-1..UC-13).</summary>
public class ControllerTests
{
    private readonly Fixture _f = new();

    private static T Ok<T>(ActionResult<T> result) =>
        Assert.IsAssignableFrom<T>(
            Assert.IsType<OkObjectResult>(result.Result).Value);

    private static ControllerContext As(int operatorId) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim("sub", operatorId.ToString()) }, "Test"))
        }
    };

    [Fact]
    public async Task Login_ReturnsOkWithToken()
    {
        var controller = new AuthController(_f.Auth);
        var result = await controller.Login(new LoginRequest("operator1",
            "secret"), default);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal("token-1",
            Assert.IsType<LoginResponse>(ok.Value).AccessToken);
    }

    [Fact]
    public async Task CreateCamera_Returns201()
    {
        var controller = new CamerasController(_f.Cameras);
        var request = new CameraCreateRequest("К-050", 1,
            "rtsp://10.20.1.50/ch1", 1920, 1080, 25, new DateOnly(2026, 11, 1));
        var result = await controller.Create(request, default);
        Assert.Equal(201,
            Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetCameras_ReturnsOk()
    {
        var result = await new CamerasController(_f.Cameras).GetList(null,
            null, default);
        Assert.Equal(2, Ok(result).Count);
    }

    [Fact]
    public async Task RegisterAlarm_ReturnsCreatedAtCardRoute()
    {
        var controller = new AlarmsController(_f.Alarms);
        var result = await controller.Register(_f.Request(), default);
        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal("Get", created.ActionName);
        Assert.Equal(1L, created.RouteValues!["alarmId"]);
    }

    [Fact]
    public async Task AlarmWorkflow_UsesOperatorIdFromToken()
    {
        var id = await _f.RegisterAlarmAsync();
        var controller = new AlarmsController(_f.Alarms)
        {
            ControllerContext = As(2)
        };
        var taken = await controller.Take(id, default);
        var card = Ok(taken);
        var confirmed = await controller.Confirm(id, new ConfirmRequest(false,
            1, null), default);
        Assert.Equal(2, card.OperatorId);
        Assert.Equal(201,
            Assert.IsType<ObjectResult>(confirmed.Result).StatusCode);
    }

    [Fact]
    public async Task RejectAndReadAlarm_ReturnOk()
    {
        var id = await _f.RegisterAlarmAsync();
        var controller = new AlarmsController(_f.Alarms)
        {
            ControllerContext = As(1)
        };
        await controller.Take(id, default);
        var rejected = await controller.Reject(id, new RejectRequest(1),
            default);
        var feed = await controller.GetFeed("rejected", default);
        var card = await controller.Get(id, default);
        Assert.IsType<OkObjectResult>(rejected.Result);
        Assert.Single(Ok(feed));
        Assert.IsType<OkObjectResult>(card.Result);
    }

    [Fact]
    public async Task IncidentEndpoints_ReturnOk()
    {
        var id = await _f.OpenIncidentAsync();
        var controller = new IncidentsController(_f.Incidents);
        var notified = await controller.Notify(id,
            new NotifyRequest(new() { 1 }), default);
        var closed = await controller.Close(id,
            new CloseIncidentRequest("Готово"), default);
        var page = await controller.GetPage(null, null, null, 1, 20, default);
        Assert.IsType<OkObjectResult>(notified.Result);
        Assert.IsType<OkObjectResult>(closed.Result);
        Assert.Equal(1, Ok(page).Total);
    }

    [Fact]
    public async Task Dictionaries_ReturnOk()
    {
        var result = await new DictionariesController(_f.Dictionaries)
            .Get(default);
        Assert.Equal(3, Ok(result).EmergencyServices.Count);
    }

    [Fact]
    public void ApplicationServices_AreRegisteredAsScoped()
    {
        var services = new ServiceCollection().AddApplicationServices();
        var scoped = services.Where(d =>
            d.Lifetime == ServiceLifetime.Scoped).Select(d =>
            d.ServiceType).ToList();
        Assert.Equal(5, scoped.Count);
        Assert.Contains(typeof(AlarmService), scoped);
    }
}

/// <summary>ФТ-19: публикация изменений тревог подписчикам (шаблон
/// Observer).</summary>
public class AlarmNotifierTests
{
    private sealed class RecordingProxy : IClientProxy
    {
        public List<(string Method, object?[] Args)> Calls { get; } = new();

        public Task SendCoreAsync(string method, object?[] args,
            CancellationToken ct = default)
        {
            Calls.Add((method, args));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeClients : IHubClients
    {
        public RecordingProxy Proxy { get; } = new();
        public string? Group_ { get; private set; }

        public IClientProxy Group(string groupName)
        {
            Group_ = groupName;
            return Proxy;
        }

        public IClientProxy All => Proxy;

        public IClientProxy AllExcept(
            IReadOnlyList<string> excludedConnectionIds) => Proxy;

        public IClientProxy Client(string connectionId) => Proxy;

        public IClientProxy Clients(IReadOnlyList<string> connectionIds)
            => Proxy;

        public IClientProxy GroupExcept(string groupName,
            IReadOnlyList<string> excludedConnectionIds) => Proxy;

        public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy;

        public IClientProxy User(string userId) => Proxy;

        public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy;
    }

    private sealed class FakeGroups : IGroupManager
    {
        public List<(string Connection, string Group)> Added { get; } = new();

        public Task AddToGroupAsync(string connectionId, string groupName,
            CancellationToken ct = default)
        {
            Added.Add((connectionId, groupName));
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName,
            CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeHubContext : IHubContext<AlarmHub>
    {
        public FakeClients FakeClients { get; } = new();
        public IHubClients Clients => FakeClients;
        public IGroupManager Groups { get; } = new FakeGroups();
    }

    private sealed class FakeCallerContext : HubCallerContext
    {
        public override string ConnectionId => "conn-1";
        public override string? UserIdentifier => null;
        public override ClaimsPrincipal? User => null;
        public override IDictionary<object,
            object?> Items { get; } = new Dictionary<object, object?>();
        public override IFeatureCollection Features =>
            new FeatureCollection();
        public override CancellationToken ConnectionAborted => default;
        public override void Abort() { }
    }

    private static AlarmFeedItemDto Item() => new(1, "К-021",
        "пр. Победителей, 84", "collision", 0.96m, "new",
        DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, null);

    [Fact]
    public async Task RegisteredAlarm_IsSentToSubscribersGroup()
    {
        var hub = new FakeHubContext();
        await new SignalRAlarmNotifier(hub).AlarmRegisteredAsync(Item(),
            default);
        Assert.Equal(AlarmHub.SubscribersGroup, hub.FakeClients.Group_);
        Assert.Equal("alarmRegistered",
            Assert.Single(hub.FakeClients.Proxy.Calls).Method);
    }

    [Fact]
    public async Task ChangedAlarm_IsSentToSubscribersGroup()
    {
        var hub = new FakeHubContext();
        await new SignalRAlarmNotifier(hub).AlarmChangedAsync(Item(), default);
        Assert.Equal("alarmChanged",
            Assert.Single(hub.FakeClients.Proxy.Calls).Method);
    }

    [Fact]
    public async Task ConnectedClient_JoinsSubscribersGroup()
    {
        var groups = new FakeGroups();
        var hub = new AlarmHub { Context = new FakeCallerContext(),
            Groups = groups };
        await hub.OnConnectedAsync();
        Assert.Equal(("conn-1", "operators"), Assert.Single(groups.Added));
    }
}
