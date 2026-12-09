namespace Dashop.Api.Infrastructure.Options;

/// <summary>Where Kafka is and which topic we write to. Both come from configuration, never from code.</summary>
public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";

    /// <summary>Kafka address. Locally localhost:9092, in Docker kafka:29092 (env var Kafka__BootstrapServers).</summary>
    public string BootstrapServers { get; set; } = string.Empty;

    public string Topic { get; set; } = string.Empty;
}
