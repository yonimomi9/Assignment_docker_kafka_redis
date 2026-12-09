using System.Text.Json;
using Dashop.Api.Infrastructure;
using Dashop.Api.Infrastructure.Options;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Dashop.Api.Repositories;

/// <summary>Reads the notification list from Redis. The consumer (a later part) pushes new items to the front with LPUSH.</summary>
public sealed class RedisNotificationRepository : INotificationRepository
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisNotificationRepository> _logger;
    private readonly RedisKey _key;
    private readonly int _maxItems;

    public RedisNotificationRepository(
        IConnectionMultiplexer redis, IOptions<RedisOptions> options, ILogger<RedisNotificationRepository> logger)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Key) || settings.MaxItems < 1)
        {
            throw new InvalidOperationException("Redis:Key must be set and Redis:MaxItems must be at least 1.");
        }

        _redis = redis;
        _logger = logger;
        _key = settings.Key;
        _maxItems = settings.MaxItems;
    }

    public async Task<IReadOnlyList<Notification>> GetLatestAsync(CancellationToken ct = default)
    {
        RedisValue[] items;
        try
        {
            // LRANGE 0 (max-1) = the first MaxItems entries. LPUSH puts the newest first, so this is newest first.
            items = await _redis.GetDatabase().ListRangeAsync(_key, 0, _maxItems - 1).WaitAsync(ct);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            throw new RedisUnavailableException("The notifications could not be loaded right now. Try again in a moment.", ex);
        }

        var result = new List<Notification>(items.Length);
        foreach (var item in items)
        {
            var notification = TryParse(item);
            if (notification is not null)
            {
                result.Add(notification);
            }
        }

        return result;
    }

    public async Task AddAsync(Notification notification, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(notification, NotificationJson.Options);
        try
        {
            // A transaction: Redis runs LPUSH and LTRIM together, so a crash cannot leave only one of them done.
            var transaction = _redis.GetDatabase().CreateTransaction();
            var push = transaction.ListLeftPushAsync(_key, json);
            var trim = transaction.ListTrimAsync(_key, 0, _maxItems - 1);
            await transaction.ExecuteAsync().WaitAsync(ct);
            await Task.WhenAll(push, trim);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            throw new RedisUnavailableException("The notification could not be saved right now.", ex);
        }
    }

    /// <summary>One bad entry must not break the whole list: log it and skip it.</summary>
    private Notification? TryParse(RedisValue item)
    {
        try
        {
            return NotificationJson.Parse(item.ToString());
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Skipped a stored notification that is not valid: {Item}", item.ToString());
            return null;
        }
    }
}
