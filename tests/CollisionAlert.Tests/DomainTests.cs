// tests/CollisionAlert.Tests/DomainTests.cs
using CollisionAlert.Domain;

namespace CollisionAlert.Tests;

/// <summary>ФТ-5, ФТ-6, ФТ-9..ФТ-12: правила жизненного цикла
/// тревоги.</summary>
public class AlarmTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 9, 0, 0,
        TimeSpan.Zero);

    private static Alarm NewAlarm(AlarmKind kind = AlarmKind.Collision,
        decimal? probability = 0.96m,
        short? modelId = 1, VideoSegment? segment = null,
        DateTimeOffset? eventAt = null) =>
        Alarm.Register(1, modelId, kind, eventAt ?? Now.AddSeconds(-20),
            probability, Now,
            Array.Empty<AlarmParticipant>(), segment);

    private static VideoSegment Segment(int seconds) => new()
    {
        ObjectKey = "alarms/1.mp4", StartedAt = Now.AddMinutes(-5),
        EndedAt = Now.AddMinutes(-5).AddSeconds(seconds), SizeBytes = 1024,
        Sha256 = new string('a', 64)
    };

    private static Alarm InProgress(int operatorId = 1,
        VideoSegment? segment = null)
    {
        var alarm = NewAlarm(segment: segment);
        alarm.Take(operatorId, Now.AddMinutes(1));
        return alarm;
    }

    [Fact]
    public void Register_ValidCollision_CreatesNewAlarmWithoutOperator()
    {
        var alarm = NewAlarm();
        Assert.Equal(AlarmStatus.New, alarm.Status);
        Assert.Null(alarm.OperatorId);
        Assert.Equal(0.96m, alarm.Probability);
        Assert.Equal(Now, alarm.CreatedAt);
    }

    [Fact]
    public void Register_EventLaterThanNow_Throws() =>
        Assert.Throws<DomainValidationException>(() =>
            NewAlarm(eventAt: Now.AddSeconds(1)));

    [Theory]
    [InlineData(1.01)]
    [InlineData(-0.01)]
    public void Register_ProbabilityOutOfRange_Throws(double probability) =>
        Assert.Throws<DomainValidationException>(() =>
            NewAlarm(probability: (decimal)probability));

    [Fact]
    public void Register_CollisionWithoutProbability_Throws() =>
        Assert.Throws<DomainValidationException>(() =>
            NewAlarm(probability: null));

    [Fact]
    public void Register_CollisionWithoutModel_Throws() =>
        Assert.Throws<DomainValidationException>(() =>
            NewAlarm(modelId: null));

    [Fact]
    public void Register_SignalLostWithoutProbabilityAndModel_IsAllowed()
    {
        var alarm = NewAlarm(AlarmKind.SignalLost, probability: null,
            modelId: null);
        Assert.Equal(AlarmKind.SignalLost, alarm.Kind);
        Assert.Null(alarm.Probability);
    }

    [Theory]
    [InlineData(121)]
    [InlineData(0)]
    [InlineData(-5)]
    public void Register_SegmentDurationInvalid_Throws(int seconds) =>
        Assert.Throws<DomainValidationException>(() =>
            NewAlarm(segment: Segment(seconds)));

    [Fact]
    public void Register_SegmentOf120Seconds_IsAccepted() =>
        Assert.NotNull(NewAlarm(segment: Segment(120)).Segment);

    [Fact]
    public void Register_SegmentRetentionIs90Days()
    {
        var alarm = NewAlarm(segment: Segment(25));
        Assert.Equal(new DateOnly(2027, 2, 8), alarm.Segment!.RetainUntil);
    }

    [Fact]
    public void Take_NewAlarm_MovesToInProgressAndStoresOperator()
    {
        var alarm = NewAlarm();
        alarm.Take(7, Now.AddMinutes(1));
        Assert.Equal(AlarmStatus.InProgress, alarm.Status);
        Assert.Equal(7, alarm.OperatorId);
        Assert.Equal(Now.AddMinutes(1), alarm.TakenAt);
    }

    [Fact]
    public void Take_AlarmAlreadyInProgress_Throws() =>
        Assert.Throws<InvalidAlarmTransitionException>(() =>
            InProgress().Take(2, Now));

    [Fact]
    public void Confirm_ByOwner_ExtendsRetentionToThreeYears()
    {
        var alarm = InProgress(1, Segment(25));
        alarm.Confirm(1, Now.AddMinutes(2));
        Assert.Equal(AlarmStatus.Confirmed, alarm.Status);
        Assert.Equal(Now.AddMinutes(2), alarm.DecidedAt);
        Assert.Equal(new DateOnly(2029, 11, 10), alarm.Segment!.RetainUntil);
    }

    [Fact]
    public void Confirm_ByAnotherOperator_Throws() =>
        Assert.Throws<AlarmOwnershipException>(() => InProgress(1).Confirm(2,
            Now));

    [Fact]
    public void Confirm_NewAlarm_Throws() =>
        Assert.Throws<InvalidAlarmTransitionException>(() =>
            NewAlarm().Confirm(1, Now));

    [Fact]
    public void Reject_ByOwner_MovesToRejectedAndStoresReason()
    {
        var alarm = InProgress(1, Segment(25));
        alarm.Reject(1, 3, Now.AddMinutes(2));
        Assert.Equal(AlarmStatus.Rejected, alarm.Status);
        Assert.Equal((short)3, alarm.ReasonId);
        Assert.Equal(new DateOnly(2027, 2, 8), alarm.Segment!.RetainUntil);
    }

    [Fact]
    public void Reject_ByAnotherOperator_Throws() =>
        Assert.Throws<AlarmOwnershipException>(() => InProgress(1).Reject(2, 3,
            Now));

    [Fact]
    public void Reject_NewAlarm_Throws() =>
        Assert.Throws<InvalidAlarmTransitionException>(() =>
            NewAlarm().Reject(1, 3, Now));

    [Theory]
    [InlineData(AlarmStatus.Confirmed)]
    [InlineData(AlarmStatus.Rejected)]
    public void ClosedAlarm_RejectsEveryAction(AlarmStatus finalStatus)
    {
        var alarm = InProgress();
        if (finalStatus == AlarmStatus.Confirmed) alarm.Confirm(1,
            Now); else alarm.Reject(1, 1, Now);
        Assert.Throws<InvalidAlarmTransitionException>(() => alarm.Take(1,
            Now));
        Assert.Throws<InvalidAlarmTransitionException>(() => alarm.Confirm(1,
            Now));
        Assert.Throws<InvalidAlarmTransitionException>(() => alarm.Reject(1, 1,
            Now));
    }

    [Fact]
    public void TransitionError_MessageNamesActionAndStatusInRussian()
    {
        var error = Assert.Throws<InvalidAlarmTransitionException>(() =>
            InProgress().Take(2, Now));
        Assert.Contains("взять в работу", error.Message);
        Assert.Contains("в работе", error.Message);
    }

    [Fact]
    public void TransitionError_UnknownActionAndStatus_UsesRawNames()
    {
        var error = new InvalidAlarmTransitionException((AlarmStatus)42,
            "Archive");
        Assert.Contains("Archive", error.Message);
        Assert.Contains("42", error.Message);
    }

    [Theory]
    [InlineData(AlarmStatus.New)]
    [InlineData(AlarmStatus.InProgress)]
    [InlineData(AlarmStatus.Confirmed)]
    [InlineData(AlarmStatus.Rejected)]
    public void StateFactory_ReturnsStateWithSameStatus(AlarmStatus status) =>
        Assert.Equal(status, AlarmStateFactory.For(status).Status);

    [Fact]
    public void StateFactory_UnknownStatus_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AlarmStateFactory.For((AlarmStatus)99));
}

/// <summary>ФТ-13, ФТ-14: правила инцидента.</summary>
public class IncidentTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 9, 0, 0,
        TimeSpan.Zero);
    private static readonly EmergencyService Fire = new() { Id = 1,
        Name = "МЧС", Phone = "101" };
    private static readonly EmergencyService Police = new() { Id = 2,
        Name = "ГАИ", Phone = "102" };

    private static Incident Open(int lanes = 2) => Incident.Open(1, 1, true,
        lanes, "Две полосы", Now);

    [Fact]
    public void Open_ValidData_CreatesOpenIncident()
    {
        var incident = Open();
        Assert.Equal(IncidentStatus.Open, incident.Status);
        Assert.Equal((short)2, incident.LanesBlocked);
        Assert.Empty(incident.Notifications);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(9)]
    public void Open_LanesOutOfRange_Throws(int lanes) =>
        Assert.Throws<DomainValidationException>(() => Open(lanes));

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void Open_LanesOnBounds_IsAccepted(int lanes) =>
        Assert.Equal((short)lanes, Open(lanes).LanesBlocked);

    [Fact]
    public void AddNotification_NewService_RecordsSentNotification()
    {
        var incident = Open();
        var notification = incident.AddNotification(Fire, Now);
        Assert.Equal(NotifyStatus.Sent, notification.Status);
        Assert.Equal(Fire.Id, Assert.Single(incident.Notifications).ServiceId);
    }

    [Fact]
    public void AddNotification_SameServiceTwice_Throws()
    {
        var incident = Open();
        incident.AddNotification(Fire, Now);
        Assert.Throws<IncidentStateException>(() =>
            incident.AddNotification(Fire, Now));
        incident.AddNotification(Police, Now);
        Assert.Equal(2, incident.Notifications.Count);
    }

    [Fact]
    public void Close_OpenIncident_SetsStatusAndTime()
    {
        var incident = Open();
        incident.Close(Now.AddHours(1), "Ликвидирован");
        Assert.Equal(IncidentStatus.Closed, incident.Status);
        Assert.Equal(Now.AddHours(1), incident.ClosedAt);
        Assert.Equal("Ликвидирован", incident.Comment);
    }

    [Fact]
    public void Close_WithBlankComment_KeepsPreviousComment()
    {
        var incident = Open();
        incident.Close(Now, " ");
        Assert.Equal("Две полосы", incident.Comment);
    }

    [Fact]
    public void Close_AlreadyClosed_Throws()
    {
        var incident = Open();
        incident.Close(Now, null);
        Assert.Throws<IncidentStateException>(() => incident.Close(Now, null));
    }

    [Fact]
    public void AddNotification_ClosedIncident_Throws()
    {
        var incident = Open();
        incident.Close(Now, null);
        Assert.Throws<IncidentStateException>(() =>
            incident.AddNotification(Fire, Now));
    }
}

/// <summary>ФТ-4: проверка данных камеры.</summary>
public class CameraTests
{
    private static Camera Create(string url = "rtsp://10.0.0.1/ch1",
        int width = 1920, int height = 1080, int fps = 25,
        string code = " К-050 ") =>
        Camera.Create(code, 1, url, width, height, fps, new DateOnly(2026, 11,
            1));

    [Fact]
    public void Create_ValidData_ReturnsOfflineCameraWithTrimmedCode()
    {
        var camera = Create();
        Assert.Equal(CameraStatus.Offline, camera.Status);
        Assert.Equal("К-050", camera.Code);
        Assert.Equal((short)1920, camera.FrameWidth);
    }

    [Theory]
    [InlineData("http://10.0.0.1/ch1")]
    [InlineData("10.0.0.1")]
    public void Create_UrlWithoutRtspScheme_Throws(string url) =>
        Assert.Throws<DomainValidationException>(() => Create(url: url));

    [Theory]
    [InlineData(639, 1080)]
    [InlineData(3841, 1080)]
    [InlineData(1920, 479)]
    [InlineData(1920, 2161)]
    public void Create_ResolutionOutOfRange_Throws(int width, int height) =>
        Assert.Throws<DomainValidationException>(() => Create(width: width,
            height: height));

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public void Create_FpsOutOfRange_Throws(int fps) =>
        Assert.Throws<DomainValidationException>(() => Create(fps: fps));

    [Fact]
    public void Operator_FullName_SkipsEmptyPatronymic()
    {
        var user = new Operator { LastName = "Иванов", FirstName = "Пётр",
            Patronymic = null };
        Assert.Equal("Иванов Пётр", user.FullName);
    }
}
