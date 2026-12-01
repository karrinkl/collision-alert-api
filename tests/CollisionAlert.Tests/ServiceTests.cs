// tests/CollisionAlert.Tests/ServiceTests.cs
using CollisionAlert.Application;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Mapping;
using CollisionAlert.Domain;
using CollisionAlert.Tests.Fakes;

namespace CollisionAlert.Tests;

/// <summary>ФТ-1, ФТ-2: вход в систему.</summary>
public class AuthServiceTests
{
    private readonly Fixture _f = new();

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsBearerToken()
    {
        var response = await _f.Auth.LoginAsync(new LoginRequest("operator1",
            "secret"), default);
        Assert.Equal("token-1", response.AccessToken);
        Assert.Equal("Bearer", response.TokenType);
        Assert.Equal(28800, response.ExpiresIn);
        Assert.Equal("operator", response.Operator.Role);
        Assert.Equal("Баранова Карина Николаевна", response.Operator.FullName);
    }

    [Theory]
    [InlineData("operator1", "wrong")]
    [InlineData("nobody", "secret")]
    [InlineData("admin", "secret")]
    public async Task Login_BadCredentials_ReturnsSameError(string login,
        string password)
    {
        var error = await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            _f.Auth.LoginAsync(new LoginRequest(login, password), default));
        Assert.Equal("Неверный логин или пароль.", error.Message);
    }
}

/// <summary>ФТ-3, ФТ-4: камеры.</summary>
public class CameraServiceTests
{
    private readonly Fixture _f = new();

    private static CameraCreateRequest NewCamera(string code = "К-050",
        int locationId = 1) =>
        new(code, locationId, "rtsp://10.20.1.50/ch1", 1920, 1080, 25,
            new DateOnly(2026, 11, 1));

    [Fact]
    public async Task GetList_NoFilters_ReturnsAllCamerasOrderedByCode()
    {
        var list = await _f.Cameras.GetListAsync(null, null, default);
        Assert.Equal(2, list.Count);
        Assert.Equal("К-021", list[0].Code);
        Assert.Equal("Центральный", list[0].District);
        Assert.Equal("offline", list[0].Status);
    }

    [Fact]
    public async Task GetList_DistrictFilter_ReturnsCamerasOfDistrict()
    {
        var list = await _f.Cameras.GetListAsync(2, null, default);
        Assert.Equal("К-036", Assert.Single(list).Code);
    }

    [Fact]
    public async Task GetList_StatusFilterWithoutMatches_ReturnsEmptyList() =>
        Assert.Empty(await _f.Cameras.GetListAsync(null, "online", default));

    [Fact]
    public async Task GetList_UnknownStatus_Throws() =>
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _f.Cameras.GetListAsync(null, "xx", default));

    [Fact]
    public async Task Create_ValidRequest_SavesOfflineCamera()
    {
        var camera = await _f.Cameras.CreateAsync(NewCamera(), default);
        Assert.Equal("К-050", camera.Code);
        Assert.Equal("offline", camera.Status);
        Assert.Equal("пр. Победителей, 84", camera.Address);
        Assert.Equal(1, _f.Uow.Saves);
        Assert.Equal(3, _f.Store.Cameras.Count);
    }

    [Fact]
    public async Task Create_UnknownLocation_Throws() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Cameras.CreateAsync(NewCamera(locationId: 99), default));

    [Fact]
    public async Task Create_DuplicateCode_Throws()
    {
        await Assert.ThrowsAsync<ConflictException>(() =>
            _f.Cameras.CreateAsync(NewCamera("К-021"), default));
        Assert.Equal(0, _f.Uow.Saves);
    }
}

/// <summary>ФТ-5, ФТ-7, ФТ-8, ФТ-9..ФТ-12, ФТ-19: сценарии работы с
/// тревогами.</summary>
public class AlarmServiceTests
{
    private readonly Fixture _f = new();

    [Fact]
    public async Task Register_ValidRequest_SavesNewAlarmAndPublishesToFeed()
    {
        var item = await _f.Alarms.RegisterAsync(_f.Request(), default);
        Assert.Equal("new", item.Status);
        Assert.Equal("К-021", item.CameraCode);
        Assert.Equal("collision", item.Kind);
        Assert.Null(item.OperatorId);
        Assert.Equal(1, _f.Uow.Saves);
        Assert.Equal(item.Id, Assert.Single(_f.Notifier.Registered).Id);
    }

    [Fact]
    public async Task Register_StoresParticipantsAndVideoSegment()
    {
        var id = await _f.RegisterAlarmAsync();
        var card = await _f.Alarms.GetAsync(id, default);
        var participant = Assert.Single(card.Participants);
        Assert.Equal("car", participant.VehicleClass);
        Assert.Equal(54m, participant.SpeedBefore);
        Assert.Equal("alarms/1.mp4", card.VideoSegment!.ObjectKey);
        Assert.Equal("YOLO11s + XGBoost", card.ModelName);
    }

    [Fact]
    public async Task Register_SignalLostWithoutOptionalFields_IsAccepted()
    {
        var request = new AlarmRegisterRequest(1, null, "signal_lost",
            _f.Clock.UtcNow.AddSeconds(-5), null, null, null);
        var item = await _f.Alarms.RegisterAsync(request, default);
        Assert.Equal("signal_lost", item.Kind);
        Assert.Null((await _f.Alarms.GetAsync(item.Id, default)).VideoSegment);
    }

    [Fact]
    public async Task Register_UnknownCamera_Throws() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Alarms.RegisterAsync(_f.Request(cameraId: 77), default));

    [Fact]
    public async Task Register_UnknownModel_Throws()
    {
        var request = _f.Request() with { ModelId = 42 };
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Alarms.RegisterAsync(request, default));
    }

    [Fact]
    public async Task Register_UnknownKind_Throws()
    {
        var request = _f.Request() with { Kind = "boom" };
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _f.Alarms.RegisterAsync(request, default));
    }

    [Fact]
    public async Task Register_UnknownVehicleClass_Throws()
    {
        var request = _f.Request() with
        {
            Participants = new() { new ParticipantRequest(1, "tank", 10, 0, 0,
                0, 0, 0) }
        };
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _f.Alarms.RegisterAsync(request, default));
    }

    [Fact]
    public async Task Register_InvalidAlarm_IsNotSavedNorPublished()
    {
        var request = _f.Request() with { Probability = null };
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            _f.Alarms.RegisterAsync(request, default));
        Assert.Empty(_f.Store.Alarms);
        Assert.Empty(_f.Notifier.Registered);
    }

    [Fact]
    public async Task GetFeed_WithoutStatus_ReturnsNewAndInProgressOnly()
    {
        var first = await _f.RegisterAlarmAsync();
        var second = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(second, 1, default);
        var third = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(third, 1, default);
        await _f.Alarms.RejectAsync(third, 1, new RejectRequest(1), default);
        var feed = await _f.Alarms.GetFeedAsync(null, default);
        Assert.Equal(new long[] { second, first }.OrderBy(x => x),
            feed.Select(a => a.Id).OrderBy(x => x));
    }

    [Fact]
    public async Task GetFeed_StatusList_ReturnsRequestedStatuses()
    {
        var id = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(id, 1, default);
        await _f.Alarms.RejectAsync(id, 1, new RejectRequest(2), default);
        await _f.RegisterAlarmAsync();
        var feed = await _f.Alarms.GetFeedAsync("rejected, confirmed", default);
        Assert.Equal("rejected", Assert.Single(feed).Status);
    }

    [Fact]
    public async Task GetFeed_UnknownStatus_Throws() =>
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _f.Alarms.GetFeedAsync("zzz", default));

    [Fact]
    public async Task Get_ExistingAlarm_ReturnsCard()
    {
        var id = await _f.RegisterAlarmAsync();
        var card = await _f.Alarms.GetAsync(id, default);
        Assert.Equal(id, card.Id);
        Assert.Equal(0.7m, card.Threshold);
    }

    [Fact]
    public async Task Get_MissingAlarm_Throws() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Alarms.GetAsync(99, default));

    [Fact]
    public async Task Take_NewAlarm_AssignsOperatorAndPublishesChange()
    {
        var id = await _f.RegisterAlarmAsync();
        var card = await _f.Alarms.TakeAsync(id, 1, default);
        Assert.Equal("in_progress", card.Status);
        Assert.Equal(1, card.OperatorId);
        Assert.Equal("in_progress", Assert.Single(_f.Notifier.Changed).Status);
    }

    [Fact]
    public async Task Take_AlarmTakenByAnotherOperator_Throws()
    {
        var id = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(id, 1, default);
        await Assert.ThrowsAsync<InvalidAlarmTransitionException>(() =>
            _f.Alarms.TakeAsync(id, 2, default));
    }

    [Fact]
    public async Task Take_MissingAlarm_Throws() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Alarms.TakeAsync(99, 1, default));

    [Fact]
    public async Task Confirm_ByOwner_CreatesOpenIncident()
    {
        var id = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(id, 1, default);
        var incident = await _f.Alarms.ConfirmAsync(id, 1,
            new ConfirmRequest(true, 2, "Две полосы"), default);
        Assert.Equal("open", incident.Status);
        Assert.Equal(id, incident.AlarmId);
        Assert.True(incident.Injured);
        Assert.Equal(2, incident.LanesBlocked);
        Assert.Equal("confirmed", (await _f.Alarms.GetAsync(id, default)).Status);
        Assert.Equal("confirmed", _f.Notifier.Changed.Last().Status);
    }

    [Fact]
    public async Task Confirm_ByAnotherOperator_Throws_AndCreatesNoIncident()
    {
        var id = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(id, 1, default);
        await Assert.ThrowsAsync<AlarmOwnershipException>(() =>
            _f.Alarms.ConfirmAsync(id, 2, new ConfirmRequest(false, 0, null),
            default));
        Assert.Empty(_f.Store.Incidents);
    }

    [Fact]
    public async Task Confirm_TooManyLanes_Throws_AndCreatesNoIncident()
    {
        var id = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(id, 1, default);
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            _f.Alarms.ConfirmAsync(id, 1, new ConfirmRequest(false, 9, null),
            default));
        Assert.Empty(_f.Store.Incidents);
    }

    [Fact]
    public async Task Reject_ByOwner_StoresReasonName()
    {
        var id = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(id, 1, default);
        var card = await _f.Alarms.RejectAsync(id, 1, new RejectRequest(2),
            default);
        Assert.Equal("rejected", card.Status);
        Assert.Equal("Блики фар", card.RejectReason);
    }

    [Fact]
    public async Task Reject_UnknownReason_Throws()
    {
        var id = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(id, 1, default);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Alarms.RejectAsync(id, 1, new RejectRequest(99), default));
    }

    [Fact]
    public async Task Reject_AlarmNotTaken_Throws()
    {
        var id = await _f.RegisterAlarmAsync();
        await Assert.ThrowsAsync<InvalidAlarmTransitionException>(() =>
            _f.Alarms.RejectAsync(id, 1, new RejectRequest(1), default));
    }

    [Fact]
    public async Task Confirm_AlreadyConfirmedAlarm_Throws()
    {
        var id = await _f.RegisterAlarmAsync();
        await _f.Alarms.TakeAsync(id, 1, default);
        await _f.Alarms.ConfirmAsync(id, 1, new ConfirmRequest(false, 0, null),
            default);
        await Assert.ThrowsAsync<InvalidAlarmTransitionException>(() =>
            _f.Alarms.ConfirmAsync(id, 1, new ConfirmRequest(false, 0, null),
            default));
        Assert.Single(_f.Store.Incidents);
    }
}

/// <summary>ФТ-13, ФТ-14, ФТ-15: инциденты.</summary>
public class IncidentServiceTests
{
    private readonly Fixture _f = new();

    [Fact]
    public async Task Notify_KnownServices_AddsSentNotifications()
    {
        var id = await _f.OpenIncidentAsync();
        var incident = await _f.Incidents.NotifyAsync(id,
            new NotifyRequest(new() { 1, 2, 2 }), default);
        Assert.Equal(2, incident.Notifications.Count);
        Assert.True(incident.Notifications.All(n => n.Status == "sent"));
        Assert.Equal(new short[] { 1, 2 }, _f.Sender.Sent);
    }

    [Fact]
    public async Task Notify_ChannelFailure_MarksFailedAndKeepsOthers()
    {
        var id = await _f.OpenIncidentAsync();
        _f.Sender.FailFor.Add(3);
        var incident = await _f.Incidents.NotifyAsync(id,
            new NotifyRequest(new() { 2, 3 }), default);
        Assert.Equal("sent",
            incident.Notifications.Single(n => n.ServiceId == 2).Status);
        Assert.Equal("failed",
            incident.Notifications.Single(n => n.ServiceId == 3).Status);
    }

    [Fact]
    public async Task Notify_CancelledRequest_PropagatesCancellation()
    {
        var id = await _f.OpenIncidentAsync();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _f.Incidents.NotifyAsync(id, new NotifyRequest(new() { 1 }),
            cts.Token));
    }

    [Fact]
    public async Task Notify_ServiceAlreadyNotified_Throws()
    {
        var id = await _f.OpenIncidentAsync();
        await _f.Incidents.NotifyAsync(id, new NotifyRequest(new() { 2 }),
            default);
        await Assert.ThrowsAsync<IncidentStateException>(() =>
            _f.Incidents.NotifyAsync(id, new NotifyRequest(new() { 2 }),
            default));
    }

    [Fact]
    public async Task Notify_UnknownService_Throws()
    {
        var id = await _f.OpenIncidentAsync();
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Incidents.NotifyAsync(id, new NotifyRequest(new() { 42 }),
            default));
    }

    [Fact]
    public async Task Notify_MissingIncident_Throws() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Incidents.NotifyAsync(9, new NotifyRequest(new() { 1 }),
            default));

    [Fact]
    public async Task Close_OpenIncident_ReturnsClosedIncident()
    {
        var id = await _f.OpenIncidentAsync();
        var incident = await _f.Incidents.CloseAsync(id,
            new CloseIncidentRequest("Ликвидирован"), default);
        Assert.Equal("closed", incident.Status);
        Assert.Equal("Ликвидирован", incident.Comment);
        Assert.NotNull(incident.ClosedAt);
    }

    [Fact]
    public async Task Close_ClosedIncident_Throws()
    {
        var id = await _f.OpenIncidentAsync();
        await _f.Incidents.CloseAsync(id, new CloseIncidentRequest(null),
            default);
        await Assert.ThrowsAsync<IncidentStateException>(() =>
            _f.Incidents.CloseAsync(id, new CloseIncidentRequest(null),
            default));
    }

    [Fact]
    public async Task Close_MissingIncident_Throws() =>
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Incidents.CloseAsync(9, new CloseIncidentRequest(null),
            default));

    [Fact]
    public async Task Notify_ClosedIncident_Throws()
    {
        var id = await _f.OpenIncidentAsync();
        await _f.Incidents.CloseAsync(id, new CloseIncidentRequest(null),
            default);
        await Assert.ThrowsAsync<IncidentStateException>(() =>
            _f.Incidents.NotifyAsync(id, new NotifyRequest(new() { 1 }),
            default));
    }

    [Fact]
    public async Task GetPage_StatusFilter_ReturnsMatchingIncidentsWithTotal()
    {
        var open = await _f.OpenIncidentAsync();
        var closed = await _f.OpenIncidentAsync();
        await _f.Incidents.CloseAsync(closed, new CloseIncidentRequest(null),
            default);
        var page = await _f.Incidents.GetPageAsync(new IncidentFilter(null,
            null, "open", 1, 20), default);
        Assert.Equal(open, Assert.Single(page.Items).Id);
        Assert.Equal(1, page.Total);
    }

    [Theory]
    [InlineData(0, 500, 1, 100)]
    [InlineData(-3, 0, 1, 1)]
    [InlineData(2, 20, 2, 20)]
    public async Task GetPage_PagingIsNormalized(int page, int size,
        int expectedPage, int expectedSize)
    {
        var result = await _f.Incidents.GetPageAsync(new IncidentFilter(null,
            null, null, page, size), default);
        Assert.Equal(expectedPage, result.Page);
        Assert.Equal(expectedSize, result.PageSize);
    }

    [Fact]
    public async Task GetPage_UnknownStatus_Throws() =>
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _f.Incidents.GetPageAsync(new IncidentFilter(null, null, "x", 1,
            20), default));

    [Fact]
    public async Task GetPage_PeriodStartAfterEnd_Throws()
    {
        var to = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _f.Incidents.GetPageAsync(new IncidentFilter(to.AddDays(1), to,
            null, 1, 20), default));
    }
}

/// <summary>ФТ-16: справочники.</summary>
public class DictionaryServiceTests
{
    [Fact]
    public async Task Get_ReturnsAllDictionariesWithReasonsOrderedByHotkey()
    {
        var dictionaries = await new Fixture().Dictionaries.GetAsync(default);
        Assert.Equal(5, dictionaries.RejectReasons.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 },
            dictionaries.RejectReasons.Select(r => r.Hotkey));
        Assert.Equal(3, dictionaries.EmergencyServices.Count);
        Assert.Equal("Советский", dictionaries.Districts[1].Name);
    }
}

/// <summary>Служебные преобразования: имена перечислений в API.</summary>
public class EnumNamesTests
{
    [Theory]
    [InlineData(AlarmStatus.InProgress, "in_progress")]
    [InlineData(AlarmStatus.New, "new")]
    public void ToApi_ConvertsToSnakeCase(AlarmStatus status,
        string expected) =>
        Assert.Equal(expected, EnumNames.ToApi(status));

    [Theory]
    [InlineData("in_progress", true)]
    [InlineData("IN_PROGRESS", true)]
    [InlineData("inprogress", true)]
    [InlineData("unknown", false)]
    [InlineData(null, false)]
    public void TryParse_AcceptsSnakeCaseInAnyCase(string? text,
        bool expected) =>
        Assert.Equal(expected, EnumNames.TryParse<AlarmStatus>(text, out _));
}
