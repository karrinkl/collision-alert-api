namespace CollisionAlert.Domain;

/// <summary>Зарегистрированное ДТП. Создаётся после подтверждения тревоги
/// оператором.</summary>
public sealed class Incident
{
    public const int MaxLanesBlocked = 8;

    public long Id { get; private set; }
    public long AlarmId { get; private set; }
    public int OpenedById { get; private set; }
    public bool Injured { get; private set; }
    public short LanesBlocked { get; private set; }
    public string? Comment { get; private set; }
    public IncidentStatus Status { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public List<IncidentNotification> Notifications { get; } = new();

    private Incident()
    {
    }

    /// <summary>Открывает инцидент по подтверждённой тревоге.</summary>
    public static Incident Open(long alarmId, int operatorId, bool injured,
        int lanesBlocked, string? comment, DateTimeOffset openedAt)
    {
        if (lanesBlocked is < 0 or > MaxLanesBlocked)
            throw new DomainValidationException(
                "Число перекрытых полос должно быть от 0 до 8.");
        return new Incident
        {
            AlarmId = alarmId,
            OpenedById = operatorId,
            Injured = injured,
            LanesBlocked = (short)lanesBlocked,
            Comment = comment,
            Status = IncidentStatus.Open,
            OpenedAt = openedAt
        };
    }

    /// <summary>Фиксирует успешно отправленное оповещение службе.</summary>
    public IncidentNotification AddNotification(EmergencyService service,
        DateTimeOffset when)
    {
        EnsureOpen();
        if (Notifications.Any(n => n.ServiceId == service.Id))
            throw new IncidentStateException(
                $"Служба «{service.Name}» уже оповещена об инциденте.");
        var notification = new IncidentNotification
        {
            IncidentId = Id,
            ServiceId = service.Id,
            Status = NotifyStatus.Sent,
            SentAt = when
        };
        Notifications.Add(notification);
        return notification;
    }

    /// <summary>Помечает оповещение службы как неотправленное.</summary>
    public void MarkNotificationFailed(EmergencyService service)
    {
        var notification = Notifications.First(
            n => n.ServiceId == service.Id);
        notification.Status = NotifyStatus.Failed;
    }

    /// <summary>Закрывает инцидент. Пустой комментарий не меняет прежний.</summary>
    public void Close(DateTimeOffset when, string? comment)
    {
        EnsureOpen();
        Status = IncidentStatus.Closed;
        ClosedAt = when;
        if (!string.IsNullOrWhiteSpace(comment))
            Comment = comment;
    }

    private void EnsureOpen()
    {
        if (Status == IncidentStatus.Closed)
            throw new IncidentStateException("Инцидент закрыт.");
    }
}
