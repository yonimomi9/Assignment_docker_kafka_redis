namespace Dashop.Api.Infrastructure;

/// <summary>
/// Kafka did not confirm the message in time (down, unreachable, or the topic is not usable).
/// ExceptionHandlingMiddleware turns it into a 503 ProblemDetails.
/// </summary>
public sealed class KafkaUnavailableException(string message, Exception inner) : Exception(message, inner);
