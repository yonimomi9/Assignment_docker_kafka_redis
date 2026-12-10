namespace Dashop.Api.Infrastructure;

/// <summary>Redis did not answer (down, unreachable or too slow). The middleware turns it into a 503.</summary>
public sealed class RedisUnavailableException(string message, Exception inner) : Exception(message, inner);
