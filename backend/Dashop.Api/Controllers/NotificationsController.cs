using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

/// <summary>System notifications. Admin only (a non-Admin gets 403, no token gets 401).</summary>
[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    /// <summary>
    /// Sends a notification to Kafka. 202 with the full message: it was accepted for delivery, it is not
    /// stored for reading yet. 400 for a missing or too long title/body or a wrong severity.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<NotificationDto>> Send([FromBody] CreateNotificationRequest request, CancellationToken ct)
    {
        var notification = await _notifications.SendAsync(request, CurrentUserName(), ct);
        return Accepted(notification);
    }

    /// <summary>
    /// The stored notifications, newest first (at most Redis:MaxItems). Read from Redis, not from Kafka, so a
    /// message sent a moment ago may not be there yet. 503 if Redis is down.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetLatest(CancellationToken ct)
    {
        return Ok(await _notifications.GetLatestAsync(ct));
    }

    /// <summary>The logged-in user's name, from the token's "unique_name" claim (written by TokenService).</summary>
    private string CurrentUserName() =>
        User.FindFirst("unique_name")?.Value
        ?? throw new InvalidOperationException("The token has no unique_name claim.");
}
