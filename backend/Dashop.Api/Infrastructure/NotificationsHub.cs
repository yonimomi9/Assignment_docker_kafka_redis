using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Dashop.Api.Infrastructure;

/// <summary>
/// The door for live toasts at /hubs/notifications. Any logged-in user may connect (Admin or Operator).
/// It has no methods a client can call: the server only pushes the event "notification" to everyone connected.
/// </summary>
[Authorize]
public sealed class NotificationsHub : Hub
{
    /// <summary>The event name the server sends and the browser listens for.</summary>
    public const string EventName = "notification";

    private readonly ILogger<NotificationsHub> _logger;

    public NotificationsHub(ILogger<NotificationsHub> logger)
    {
        _logger = logger;
    }

    // These two are called by SignalR itself (not by clients), once per connection.
    public override Task OnConnectedAsync()
    {
        _logger.LogInformation("Hub client connected: connection {ConnectionId}, user {User}",
            Context.ConnectionId, Context.User?.Identity?.Name);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Hub client disconnected: connection {ConnectionId}, user {User}{Reason}",
            Context.ConnectionId, Context.User?.Identity?.Name, exception is null ? "" : $" ({exception.Message})");
        return base.OnDisconnectedAsync(exception);
    }
}
