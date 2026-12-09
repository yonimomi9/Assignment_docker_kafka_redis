using Dashop.Api.Models;

namespace Dashop.Api.Dtos;

/// <summary>What the API shows about a notification: {id, title, body, severity, createdAt, sentBy}.</summary>
public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Body,
    NotificationSeverity Severity,
    DateTimeOffset CreatedAt,
    string SentBy)
{
    public static NotificationDto From(Notification n) =>
        new(n.Id, n.Title, n.Body, n.Severity, n.CreatedAt, n.SentBy);
}
