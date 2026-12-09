namespace Dashop.Api.Models;

/// <summary>
/// A system notification: the message that travels through Kafka. All values are set by the server
/// (the client sends only title, body and severity). Private setters; the constructor also lets System.Text.Json
/// read it back later (the consumer).
/// </summary>
public sealed class Notification
{
    public Notification(Guid id, string title, string body, NotificationSeverity severity, DateTimeOffset createdAt, string sentBy)
    {
        Id = id;
        Title = title;
        Body = body;
        Severity = severity;
        CreatedAt = createdAt;
        SentBy = sentBy;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string Body { get; private set; }
    public NotificationSeverity Severity { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string SentBy { get; private set; }
}
