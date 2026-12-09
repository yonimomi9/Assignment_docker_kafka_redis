using Confluent.Kafka;
using Dashop.Api.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace Dashop.Api.Infrastructure;

/// <summary>
/// Writes messages to Kafka. One instance for the whole app: the Confluent producer keeps its connection
/// and batches messages, so creating one per request would be slow.
/// </summary>
public sealed class KafkaProducer : IKafkaProducer, IDisposable
{
    private readonly IProducer<Null, string> _producer;
    private readonly string _topic;

    public KafkaProducer(IOptions<KafkaOptions> options, ILogger<KafkaProducer> logger)
    {
        var kafka = options.Value;
        if (string.IsNullOrWhiteSpace(kafka.BootstrapServers) || string.IsNullOrWhiteSpace(kafka.Topic))
        {
            throw new InvalidOperationException("Kafka:BootstrapServers and Kafka:Topic must be set.");
        }

        _topic = kafka.Topic;
        // Building the producer does not wait for Kafka: it connects in the background, and a failure here only logs.
        _producer = new ProducerBuilder<Null, string>(new ProducerConfig { BootstrapServers = kafka.BootstrapServers }).Build();
        logger.LogInformation("Kafka producer ready: {BootstrapServers}, topic {Topic}", kafka.BootstrapServers, kafka.Topic);
    }

    public async Task SendAsync(string value, CancellationToken ct)
    {
        await _producer.ProduceAsync(_topic, new Message<Null, string> { Value = value }, ct);
    }

    public void Dispose()
    {
        // On shutdown: send what is still waiting, then close.
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
