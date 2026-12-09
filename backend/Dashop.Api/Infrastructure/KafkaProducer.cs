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

        if (kafka.SendTimeoutSeconds < 1)
        {
            throw new InvalidOperationException("Kafka:SendTimeoutSeconds must be at least 1.");
        }

        _topic = kafka.Topic;
        // Building the producer does not wait for Kafka: it connects in the background, and a failure here only logs.
        // MessageTimeoutMs is how long one message may stay unconfirmed before its send fails.
        _producer = new ProducerBuilder<Null, string>(new ProducerConfig
        {
            BootstrapServers = kafka.BootstrapServers,
            MessageTimeoutMs = kafka.SendTimeoutSeconds * 1000,
            // "localhost" on Windows is tried as ::1 first. Docker publishes Kafka on IPv4 only, so that try fails and
            // costs about 2 seconds every time, which uses up the send timeout. IPv4 only skips it.
            BrokerAddressFamily = BrokerAddressFamily.V4
        }).Build();
        logger.LogInformation("Kafka producer ready: {BootstrapServers}, topic {Topic}", kafka.BootstrapServers, kafka.Topic);
    }

    /// <summary>Returns only after Kafka confirmed the message. A failure (also the timeout) becomes KafkaUnavailableException.</summary>
    public async Task SendAsync(string value, CancellationToken ct)
    {
        try
        {
            await _producer.ProduceAsync(_topic, new Message<Null, string> { Value = value }, ct);
        }
        catch (ProduceException<Null, string> ex)
        {
            throw new KafkaUnavailableException("The notification could not be sent right now. Try again in a moment.", ex);
        }
    }

    public void Dispose()
    {
        // On shutdown: send what is still waiting, then close.
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
