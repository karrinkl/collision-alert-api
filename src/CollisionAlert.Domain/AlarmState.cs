namespace CollisionAlert.Domain;

/// <summary>Базовое состояние тревоги: действия по умолчанию отклоняются
/// ошибкой перехода.</summary>
public abstract class AlarmState
{
    public abstract AlarmStatus Status { get; }

    public virtual void Take(Alarm alarm, int operatorId,
        DateTimeOffset when) =>
        throw new InvalidAlarmTransitionException(Status, "Take");

    public virtual void Confirm(Alarm alarm, int operatorId,
        DateTimeOffset when) =>
        throw new InvalidAlarmTransitionException(Status, "Confirm");

    public virtual void Reject(Alarm alarm, int operatorId, short reasonId,
        DateTimeOffset when) =>
        throw new InvalidAlarmTransitionException(Status, "Reject");
}

/// <summary>Новая тревога: может быть взята в работу.</summary>
public sealed class NewState : AlarmState
{
    internal static readonly NewState Instance = new();

    private NewState()
    {
    }

    public override AlarmStatus Status => AlarmStatus.New;

    public override void Take(Alarm alarm, int operatorId,
        DateTimeOffset when) => alarm.MarkInProgress(operatorId, when);
}

/// <summary>Тревога в работе: может быть подтверждена или отклонена
/// только тем оператором, который её взял.</summary>
public sealed class InProgressState : AlarmState
{
    internal static readonly InProgressState Instance = new();

    private InProgressState()
    {
    }

    public override AlarmStatus Status => AlarmStatus.InProgress;

    public override void Confirm(Alarm alarm, int operatorId,
        DateTimeOffset when)
    {
        if (alarm.OperatorId != operatorId)
            throw new AlarmOwnershipException();
        alarm.MarkConfirmed(when);
    }

    public override void Reject(Alarm alarm, int operatorId, short reasonId,
        DateTimeOffset when)
    {
        if (alarm.OperatorId != operatorId)
            throw new AlarmOwnershipException();
        alarm.MarkRejected(reasonId, when);
    }
}

/// <summary>Завершённая тревога (подтверждена или отклонена): любые действия
/// запрещены.</summary>
public sealed class ClosedState : AlarmState
{
    internal static readonly ClosedState ConfirmedInstance =
        new(AlarmStatus.Confirmed);
    internal static readonly ClosedState RejectedInstance =
        new(AlarmStatus.Rejected);

    private ClosedState(AlarmStatus status) => Status = status;

    public override AlarmStatus Status { get; }
}

/// <summary>Фабрика состояний тревоги.</summary>
public static class AlarmStateFactory
{
    public static AlarmState For(AlarmStatus status) => status switch
    {
        AlarmStatus.New => NewState.Instance,
        AlarmStatus.InProgress => InProgressState.Instance,
        AlarmStatus.Confirmed => ClosedState.ConfirmedInstance,
        AlarmStatus.Rejected => ClosedState.RejectedInstance,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status,
            "Неизвестный статус тревоги.")
    };
}
