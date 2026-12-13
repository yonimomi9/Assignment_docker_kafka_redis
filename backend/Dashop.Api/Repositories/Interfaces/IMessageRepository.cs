using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface IMessageRepository
{
    /// <summary>
    /// Adds a message. The database chooses the id, and only the newest <see cref="MessageLimits.MaxStored"/>
    /// messages are kept.
    /// </summary>
    Task<Message> AddAsync(Message message, CancellationToken ct = default);

    /// <summary>The newest messages first, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<Message>> GetLatestAsync(int limit, CancellationToken ct = default);
}

public static class MessageLimits
{
    /// <summary>The table never holds more than this, so it cannot grow forever.</summary>
    public const int MaxStored = 200;
}
