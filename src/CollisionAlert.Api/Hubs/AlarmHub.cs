using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CollisionAlert.Api.Hubs;

/// <summary>Хаб ленты тревог: клиент получает события alarmRegistered и
/// alarmChanged.</summary>
[Authorize(Roles = Roles.Staff)]
public sealed class AlarmHub : Hub
{
    public const string SubscribersGroup = "operators";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId,
            SubscribersGroup);
        await base.OnConnectedAsync();
    }
}
