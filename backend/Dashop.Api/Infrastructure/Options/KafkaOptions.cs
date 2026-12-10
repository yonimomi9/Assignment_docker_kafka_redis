namespace Dashop.Api.Infrastructure.Options;

/// <summary>Where Kafka is, which topic we use and who we are as a reader. All from configuration, never from code.</summary>
public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";

    /// <summary>Kafka address. Locally localhost:9092, in Docker kafka:29092 (env var Kafka__BootstrapServers).</summary>
    public string BootstrapServers { get; set; } = string.Empty;

    public string Topic { get; set; } = string.Empty;

    /// <summary>The consumer group of the notification reader. Kafka remembers how far this group has read.</summary>
    public string GroupId { get; set; } = string.Empty;

    /// <summary>How long a send may wait for Kafka's confirmation before it fails (a few seconds, not Kafka's default of 5 minutes).</summary>
    public int SendTimeoutSeconds { get; set; } = 5;
}
