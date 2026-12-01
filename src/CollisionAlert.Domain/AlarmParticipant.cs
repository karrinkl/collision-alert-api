namespace CollisionAlert.Domain;

/// <summary>Участник столкновения: трек транспортного средства.</summary>
public sealed class AlarmParticipant
{
    public long AlarmId { get; set; }
    public int TrackId { get; set; }
    public string VehicleClass { get; set; } = string.Empty;
    public decimal SpeedBefore { get; set; }
    public decimal SpeedAfter { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
}

/// <summary>Видеофрагмент тревоги, вырезанный из архива.</summary>
public sealed class VideoSegment
{
    public long AlarmId { get; set; }
    public string ObjectKey { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset EndedAt { get; set; }
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public DateOnly RetainUntil { get; internal set; }
}
