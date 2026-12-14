using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface IMessageRepository
{
    /// <summary>
    /// Adds a message. The database chooses the id, and only the newest <see cref="MessageLimits.MaxStored"/>
    /// messages are kept.
    /// </summary>
    Task<Message> AddAsync(Message message, CancellationToken ct = default);

    Task<Message?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Saves a changed message (matched by id). False when there is no such message.</summary>
    Task<bool> UpdateAsync(Message message, CancellationToken ct = default);

    /// <summary>Removes the message. False when there was no message with that id.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>The newest messages first, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<Message>> GetLatestAsync(int limit, CancellationToken ct = default);
}

public static class MessageLimits
{
    /// <summary>The table never holds more than this, so it cannot grow forever.</summary>
    public const int MaxStored = 200;
}
