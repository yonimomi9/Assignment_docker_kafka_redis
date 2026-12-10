using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface INotificationRepository
{
    /// <summary>The stored notifications, newest first (at most Redis:MaxItems). Throws RedisUnavailableException if Redis does not answer.</summary>
    Task<IReadOnlyList<Notification>> GetLatestAsync(CancellationToken ct = default);

    /// <summary>Puts the notification at the front of the list and cuts the list to Redis:MaxItems, in one step. Throws RedisUnavailableException if Redis does not answer.</summary>
    Task AddAsync(Notification notification, CancellationToken ct = default);
}
