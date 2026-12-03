using Dashop.Api.Models;

namespace Dashop.Api.Dtos;

/// <summary>What the API shows about a board message.</summary>
public sealed record MessageDto(int Id, MessageType Type, string Text, DateTimeOffset CreatedAt)
{
    public static MessageDto From(Message message) =>
        new(message.Id, message.Type, message.Text, message.CreatedAt);
}
