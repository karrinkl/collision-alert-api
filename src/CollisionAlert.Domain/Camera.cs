namespace CollisionAlert.Domain;

/// <summary>Камера наблюдения.</summary>
public sealed class Camera
{
    public const int MinFrameWidth = 640;
    public const int MaxFrameWidth = 3840;
    public const int MinFrameHeight = 480;
    public const int MaxFrameHeight = 2160;
    public const int MinFps = 1;
    public const int MaxFps = 60;

    public int Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public int LocationId { get; private set; }
    public Location? Location { get; internal set; }
    public string StreamUrl { get; private set; } = string.Empty;
    public short FrameWidth { get; private set; }
    public short FrameHeight { get; private set; }
    public short Fps { get; private set; }
    public DateOnly InstalledOn { get; private set; }
    public CameraStatus Status { get; private set; }

    private Camera()
    {
    }

    /// <summary>Создаёт камеру и проверяет параметры потока.</summary>
    public static Camera Create(string code, int locationId, string streamUrl,
        int width, int height, int fps, DateOnly installedOn)
    {
        if (!streamUrl.StartsWith("rtsp://",
                StringComparison.OrdinalIgnoreCase))
            throw new DomainValidationException(
                "Адрес потока должен начинаться с rtsp://.");
        if (width is < MinFrameWidth or > MaxFrameWidth)
            throw new DomainValidationException(
                $"Ширина кадра должна быть от {MinFrameWidth} " +
                $"до {MaxFrameWidth} пикселей.");
        if (height is < MinFrameHeight or > MaxFrameHeight)
            throw new DomainValidationException(
                $"Высота кадра должна быть от {MinFrameHeight} " +
                $"до {MaxFrameHeight} пикселей.");
        if (fps is < MinFps or > MaxFps)
            throw new DomainValidationException(
                $"Частота кадров должна быть от {MinFps} до {MaxFps} кадр/с.");
        return new Camera
        {
            Code = code.Trim(),
            LocationId = locationId,
            StreamUrl = streamUrl,
            FrameWidth = (short)width,
            FrameHeight = (short)height,
            Fps = (short)fps,
            InstalledOn = installedOn,
            Status = CameraStatus.Offline
        };
    }
}
