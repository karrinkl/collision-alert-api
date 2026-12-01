using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace CollisionAlert.Api.Hubs;

/// <summary>Публикация изменений тревог группе подписчиков (шаблон
/// Observer).</summary>
public sealed class SignalRAlarmNotifier : IAlarmNotifier
{
    private readonly IHubContext<AlarmHub> _hub;

    public SignalRAlarmNotifier(IHubContext<AlarmHub> hub) => _hub = hub;

    public Task AlarmRegisteredAsync(AlarmFeedItemDto alarm,
        CancellationToken ct) =>
        _hub.Clients.Group(AlarmHub.SubscribersGroup)
            .SendAsync("alarmRegistered", alarm, ct);

    public Task AlarmChangedAsync(AlarmFeedItemDto alarm,
        CancellationToken ct) =>
        _hub.Clients.Group(AlarmHub.SubscribersGroup)
            .SendAsync("alarmChanged", alarm, ct);
}
