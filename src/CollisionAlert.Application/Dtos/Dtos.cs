namespace CollisionAlert.Application.Dtos;

public sealed record LoginRequest(string Login, string Password);

public sealed record OperatorSummary(string Role, string FullName);

public sealed record LoginResponse(string AccessToken, string TokenType,
    int ExpiresIn, OperatorSummary Operator);

/// <summary>Маркер доступа и его время жизни.</summary>
public sealed record TokenResult(string AccessToken, int ExpiresIn);

public sealed record CameraCreateRequest(string Code, int LocationId,
    string StreamUrl, int Width, int Height, int Fps, DateOnly InstalledOn);

public sealed record CameraListItemDto(int Id, string Code, string District,
    string Address, string Status);

public sealed record ParticipantRequest(int TrackId, string VehicleClass,
    decimal SpeedBefore, decimal SpeedAfter, float X, float Y, float Width,
    float Height);

public sealed record VideoSegmentRequest(string ObjectKey,
    DateTimeOffset StartedAt, DateTimeOffset EndedAt, long SizeBytes,
    string Sha256);

public sealed record AlarmRegisterRequest(int CameraId, short? ModelId,
    string Kind, DateTimeOffset EventAt, decimal? Probability,
    List<ParticipantRequest>? Participants, VideoSegmentRequest? Segment);

public sealed record AlarmFeedItemDto(long Id, string CameraCode,
    string Address, string Kind, decimal? Probability, string Status,
    DateTimeOffset CreatedAt, DateTimeOffset EventAt, int? OperatorId);

public sealed record ParticipantDto(int TrackId, string VehicleClass,
    decimal SpeedBefore, decimal SpeedAfter);

public sealed record VideoSegmentDto(string ObjectKey,
    DateTimeOffset StartedAt, DateTimeOffset EndedAt, long SizeBytes,
    string Sha256, DateOnly RetainUntil);

public sealed record AlarmCardDto(long Id, string CameraCode, string Address,
    string Kind, decimal? Probability, decimal? Threshold, string Status,
    int? OperatorId, string? RejectReason, string? ModelName,
    IReadOnlyList<ParticipantDto> Participants, VideoSegmentDto? VideoSegment);

public sealed record ConfirmRequest(bool Injured, int LanesBlocked,
    string? Comment);

public sealed record RejectRequest(short ReasonId);

public sealed record IncidentNotificationDto(short ServiceId, string Status,
    DateTimeOffset SentAt);

public sealed record IncidentDto(long Id, long AlarmId, string Status,
    bool Injured, int LanesBlocked, string? Comment, DateTimeOffset? ClosedAt,
    IReadOnlyList<IncidentNotificationDto> Notifications);

/// <summary>Фильтр журнала инцидентов. Значения страницы нормализует сервис.</summary>
public sealed record IncidentFilter(DateTimeOffset? From, DateTimeOffset? To,
    string? Status, int Page, int PageSize);

public sealed record IncidentPage(IReadOnlyList<IncidentDto> Items, int Total,
    int Page, int PageSize);

public sealed record NotifyRequest(List<short> ServiceIds);

public sealed record CloseIncidentRequest(string? Comment);

public sealed record DistrictDto(short Id, string Name);

public sealed record RejectReasonDto(short Id, string Name, int Hotkey);

public sealed record EmergencyServiceDto(short Id, string Name, string Phone);

public sealed record DictionariesDto(IReadOnlyList<DistrictDto> Districts,
    IReadOnlyList<RejectReasonDto> RejectReasons,
    IReadOnlyList<EmergencyServiceDto> EmergencyServices);
