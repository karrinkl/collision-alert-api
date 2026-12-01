using CollisionAlert.Application.Abstractions;
using CollisionAlert.Domain;
using Microsoft.Extensions.Logging;

namespace CollisionAlert.Infrastructure.Notifications;

/// <summary>Канал оповещения служб по умолчанию: фиксирует отправку в журнал.
/// Реальная интеграция с внешними системами подключается при развёртывании,
/// поэтому тестами не проверяется.</summary>
public sealed class LoggingServiceNotificationSender
    : IServiceNotificationSender
{
    private readonly ILogger<LoggingServiceNotificationSender> _logger;

    public LoggingServiceNotificationSender(
        ILogger<LoggingServiceNotificationSender> logger) => _logger = logger;

    public Task SendAsync(Incident incident, EmergencyService service,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _logger.LogInformation(
            "Оповещение службы «{Service}» (тел. {Phone}) об инциденте " +
            "{IncidentId}: травмированные {Injured}, полос {Lanes}.",
            service.Name, service.Phone, incident.Id, incident.Injured,
            incident.LanesBlocked);
        return Task.CompletedTask;
    }
}
