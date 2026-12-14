namespace Dashop.Api.Models;

/// <summary>One line on the Message board. Stored in the MySQL table "messages".</summary>
public sealed class Message
{
    public Message(int id, MessageType type, string text, DateTimeOffset createdAt)
    {
        Id = id;
        Type = type;
        Text = text;
        CreatedAt = createdAt.ToStoredPrecision();
    }

    public int Id { get; private set; }
    public MessageType Type { get; private set; }
    public string Text { get; private set; }

    /// <summary>When it happened, in UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>A new message, created now. The database gives the id.</summary>
    public static Message CreateNew(MessageType type, string text, DateTimeOffset now) =>
        new(0, type, text.Trim(), now);

    /// <summary>Changes type and text. The creation time stays.</summary>
    public void Update(MessageType type, string text)
    {
        Type = type;
        Text = text.Trim();
    }
}
