namespace CollisionAlert.Domain;

/// <summary>Тип тревоги: столкновение или потеря видеосигнала.</summary>
public enum AlarmKind
{
    Collision,
    SignalLost
}

/// <summary>Статус жизненного цикла тревоги.</summary>
public enum AlarmStatus
{
    New,
    InProgress,
    Confirmed,
    Rejected
}

/// <summary>Статус инцидента.</summary>
public enum IncidentStatus
{
    Open,
    Forwarded,
    Closed
}

/// <summary>Результат отправки оповещения службе.</summary>
public enum NotifyStatus
{
    Sent,
    Failed
}

/// <summary>Состояние видеопотока камеры.</summary>
public enum CameraStatus
{
    Online,
    Offline
}
