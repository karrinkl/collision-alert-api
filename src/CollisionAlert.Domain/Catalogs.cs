namespace CollisionAlert.Domain;

/// <summary>Район города.</summary>
public sealed class District
{
    public short Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>Место установки камеры.</summary>
public sealed class Location
{
    public int Id { get; set; }
    public short DistrictId { get; set; }
    public District? District { get; set; }
    public string Address { get; set; } = string.Empty;
    public short SpeedLimit { get; set; }
}

/// <summary>Причина отклонения тревоги.</summary>
public sealed class RejectReason
{
    public short Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Hotkey { get; set; }
}

/// <summary>Экстренная служба для оповещения об инциденте.</summary>
public sealed class EmergencyService
{
    public short Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

/// <summary>Версия модели детектора.</summary>
public sealed class DetectorModel
{
    public short Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public decimal Threshold { get; set; }
    public int WindowN { get; set; }
    public int RequiredK { get; set; }
}
