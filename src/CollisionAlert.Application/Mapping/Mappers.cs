using CollisionAlert.Application.Dtos;
using CollisionAlert.Domain;

namespace CollisionAlert.Application.Mapping;

/// <summary>Преобразование сущностей предметной области в DTO ответов.</summary>
public static class Mappers
{
    public static AlarmFeedItemDto MapToFeedItem(Alarm alarm) => new(
        alarm.Id,
        alarm.Camera?.Code ?? string.Empty,
        alarm.Camera?.Location?.Address ?? string.Empty,
        EnumNames.ToApi(alarm.Kind),
        alarm.Probability,
        EnumNames.ToApi(alarm.Status),
        alarm.CreatedAt,
        alarm.EventAt,
        alarm.OperatorId);

    public static AlarmCardDto MapToCard(Alarm alarm,
        string? rejectReason = null) => new(
        alarm.Id,
        alarm.Camera?.Code ?? string.Empty,
        alarm.Camera?.Location?.Address ?? string.Empty,
        EnumNames.ToApi(alarm.Kind),
        alarm.Probability,
        alarm.Model?.Threshold,
        EnumNames.ToApi(alarm.Status),
        alarm.OperatorId,
        rejectReason ?? alarm.Reason?.Name,
        alarm.Model?.Name,
        alarm.Participants.Select(p => new ParticipantDto(p.TrackId,
            p.VehicleClass, p.SpeedBefore, p.SpeedAfter)).ToList(),
        alarm.Segment is { } segment
            ? new VideoSegmentDto(segment.ObjectKey, segment.StartedAt,
                segment.EndedAt, segment.SizeBytes, segment.Sha256,
                segment.RetainUntil)
            : null);

    public static CameraListItemDto MapToListItem(Camera camera) => new(
        camera.Id,
        camera.Code,
        camera.Location?.District?.Name ?? string.Empty,
        camera.Location?.Address ?? string.Empty,
        EnumNames.ToApi(camera.Status));

    public static IncidentDto MapToIncident(Incident incident) => new(
        incident.Id,
        incident.AlarmId,
        EnumNames.ToApi(incident.Status),
        incident.Injured,
        incident.LanesBlocked,
        incident.Comment,
        incident.ClosedAt,
        incident.Notifications.Select(n => new IncidentNotificationDto(
            n.ServiceId, EnumNames.ToApi(n.Status), n.SentAt)).ToList());
}
