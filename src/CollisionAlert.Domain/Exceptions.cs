namespace CollisionAlert.Domain;

/// <summary>Ошибка проверки бизнес-правила предметной области.</summary>
public sealed class DomainValidationException : Exception
{
    public DomainValidationException(string message) : base(message)
    {
    }
}

/// <summary>Действие с тревогой выполняет не тот оператор, который взял её
/// в работу.</summary>
public sealed class AlarmOwnershipException : Exception
{
    public AlarmOwnershipException() : base(
        "Тревога взята в работу другим оператором.")
    {
    }
}

/// <summary>Недопустимый переход тревоги в жизненном цикле.</summary>
public sealed class InvalidAlarmTransitionException : InvalidOperationException
{
    public InvalidAlarmTransitionException(AlarmStatus status, string action)
        : base(BuildMessage(status, action))
    {
    }

    private static string BuildMessage(AlarmStatus status, string action)
    {
        var actionName = action switch
        {
            "Take" => "взять в работу",
            "Confirm" => "подтвердить",
            "Reject" => "отклонить",
            _ => action
        };
        var statusName = status switch
        {
            AlarmStatus.New => "новая",
            AlarmStatus.InProgress => "в работе",
            AlarmStatus.Confirmed => "подтверждена",
            AlarmStatus.Rejected => "отклонена",
            _ => $"{status} ({(int)status})"
        };
        return $"Нельзя {actionName} тревогу в статусе «{statusName}».";
    }
}

/// <summary>Действие недопустимо для текущего состояния инцидента.</summary>
public sealed class IncidentStateException : Exception
{
    public IncidentStateException(string message) : base(message)
    {
    }
}
