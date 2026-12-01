namespace CollisionAlert.Domain;

/// <summary>Оповещение экстренной службы об инциденте.</summary>
public sealed class IncidentNotification
{
    public long IncidentId { get; internal set; }
    public short ServiceId { get; internal set; }
    public NotifyStatus Status { get; internal set; }
    public DateTimeOffset SentAt { get; internal set; }
}
