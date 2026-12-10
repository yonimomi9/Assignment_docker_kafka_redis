namespace Dashop.Api.Infrastructure.Options;

/// <summary>Where Redis is and which list holds the notifications. Used by the read side now and the consumer later.</summary>
public sealed class RedisOptions
{
    public const string SectionName = "Redis";

    /// <summary>Redis address. Locally localhost:6379, in Docker redis:6379 (env var Redis__ConnectionString).</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>Name of the Redis list, for example dashop:notifications.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>How many notifications the list keeps and the GET returns (the consumer trims to this number).</summary>
    public int MaxItems { get; set; } = 20;
}
