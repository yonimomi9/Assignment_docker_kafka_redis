using System.Text.Json.Serialization;

namespace Dashop.Api.Models;

/// <summary>One line on the Message board. Stored in messages.json.</summary>
public sealed class Message
{
    [JsonConstructor]
    public Message(int id, MessageType type, string text, DateTimeOffset createdAt)
    {
        Id = id;
        Type = type;
        Text = text;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public MessageType Type { get; private set; }
    public string Text { get; private set; }

    /// <summary>When it happened, in UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; }
}
