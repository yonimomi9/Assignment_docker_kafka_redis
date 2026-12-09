namespace Dashop.Api.Infrastructure;

/// <summary>Sends one text message to the configured Kafka topic.</summary>
public interface IKafkaProducer
{
    Task SendAsync(string value, CancellationToken ct);
}
