namespace CollisionAlert.Domain;

/// <summary>Тревога модуля аналитики. Имеет собственный жизненный цикл
/// NEW - IN_REVIEW - CONFIRMED | REJECTED.</summary>
public sealed class Alarm
{
    public const int SegmentRetentionDays = 90;
    public const int ConfirmedRetentionYears = 3;

    public long Id { get; private set; }
    public int CameraId { get; private set; }
    public Camera? Camera { get; internal set; }
    public short? ModelId { get; private set; }
    public DetectorModel? Model { get; internal set; }
    public AlarmKind Kind { get; private set; }
    public DateTimeOffset EventAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public decimal? Probability { get; private set; }
    public AlarmStatus Status { get; private set; }
    public int? OperatorId { get; private set; }
    public DateTimeOffset? TakenAt { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public short? ReasonId { get; private set; }
    public RejectReason? Reason { get; internal set; }
    public List<AlarmParticipant> Participants { get; } = new();
    public VideoSegment? Segment { get; internal set; }

    private Alarm()
    {
    }

    /// <summary>Регистрирует новую тревогу и проверяет её данные.</summary>
    public static Alarm Register(int cameraId, short? modelId, AlarmKind kind,
        DateTimeOffset eventAt, decimal? probability, DateTimeOffset now,
        IReadOnlyCollection<AlarmParticipant> participants,
        VideoSegment? segment)
    {
        if (eventAt > now)
            throw new DomainValidationException(
                "Момент события не может быть позже времени регистрации.");
        if (kind == AlarmKind.Collision)
        {
            if (probability is null)
                throw new DomainValidationException(
                    "Для тревоги о столкновении требуется вероятность.");
            if (modelId is null)
                throw new DomainValidationException(
                    "Для тревоги о столкновении требуется модель детектора.");
        }
        if (probability is < 0m or > 1m)
            throw new DomainValidationException(
                "Вероятность столкновения должна быть от 0 до 1.");
        if (segment is not null)
        {
            var duration = segment.EndedAt - segment.StartedAt;
            if (duration <= TimeSpan.Zero || duration > TimeSpan.FromSeconds(120))
                throw new DomainValidationException(
                    "Длительность видеофрагмента должна быть от 0 до 120 с.");
            segment.RetainUntil =
                DateOnly.FromDateTime(now.UtcDateTime).AddDays(
                    SegmentRetentionDays);
        }
        var alarm = new Alarm
        {
            CameraId = cameraId,
            ModelId = modelId,
            Kind = kind,
            EventAt = eventAt,
            CreatedAt = now,
            Probability = probability,
            Status = AlarmStatus.New,
            Segment = segment
        };
        alarm.Participants.AddRange(participants);
        return alarm;
    }

    public void Take(int operatorId, DateTimeOffset when) =>
        AlarmStateFactory.For(Status).Take(this, operatorId, when);

    public void Confirm(int operatorId, DateTimeOffset when) =>
        AlarmStateFactory.For(Status).Confirm(this, operatorId, when);

    public void Reject(int operatorId, short reasonId, DateTimeOffset when) =>
        AlarmStateFactory.For(Status).Reject(this, operatorId, reasonId, when);

    internal void MarkInProgress(int operatorId, DateTimeOffset when)
    {
        Status = AlarmStatus.InProgress;
        OperatorId = operatorId;
        TakenAt = when;
    }

    internal void MarkConfirmed(DateTimeOffset when)
    {
        Status = AlarmStatus.Confirmed;
        DecidedAt = when;
        if (Segment is { } segment)
            segment.RetainUntil =
                DateOnly.FromDateTime(CreatedAt.UtcDateTime).AddYears(
                    ConfirmedRetentionYears);
    }

    internal void MarkRejected(short reasonId, DateTimeOffset when)
    {
        Status = AlarmStatus.Rejected;
        ReasonId = reasonId;
        DecidedAt = when;
    }
}
