using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface IMessageRepository
{
    /// <summary>
    /// Adds a message. The new id (highest id + 1) is chosen while the file is locked, and only the newest
    /// <see cref="JsonMessageRepositoryLimits.MaxStored"/> messages are kept.
    /// </summary>
    Task<Message> AddAsync(Func<int, Message> create, CancellationToken ct = default);

    /// <summary>The newest messages first, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<Message>> GetLatestAsync(int limit, CancellationToken ct = default);
}

public static class JsonMessageRepositoryLimits
{
    /// <summary>The file never holds more than this, so it cannot grow forever.</summary>
    public const int MaxStored = 200;
}
