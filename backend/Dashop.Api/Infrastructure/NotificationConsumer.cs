using System.Diagnostics;
using System.Text.Json;
using Confluent.Kafka;
using Dashop.Api.Dtos;
using Dashop.Api.Infrastructure.Options;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

namespace Dashop.Api.Infrastructure;

/// <summary>
/// Reads notifications from the Kafka topic and saves them in Redis, one message at a time:
/// read, check, save, and only then commit (tell Kafka "this one is done"). It never stops by itself:
/// when Kafka or Redis is unavailable it waits and tries the same message again.
/// </summary>
public sealed class NotificationConsumer : BackgroundService
{
    private static readonly TimeSpan PollWait = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SameProblemLogEvery = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan PushTimeout = TimeSpan.FromSeconds(3);

    private readonly KafkaOptions _kafka;
    private readonly INotificationRepository _repository;
    private readonly IHubContext<NotificationsHub> _hub;
    private readonly ILogger<NotificationConsumer> _logger;

    // When each kind of problem was last logged, so the same problem is not logged every few seconds
    // (Kafka alternates between a few problems, so each kind is remembered on its own).
    private readonly Dictionary<string, long> _problems = [];
    private readonly Lock _problemsLock = new();
    private volatile bool _fatal;

    public NotificationConsumer(IOptions<KafkaOptions> options, INotificationRepository repository,
        IHubContext<NotificationsHub> hub, ILogger<NotificationConsumer> logger)
    {
        _hub = hub;
        _kafka = options.Value;
        if (string.IsNullOrWhiteSpace(_kafka.BootstrapServers) || string.IsNullOrWhiteSpace(_kafka.Topic)
            || string.IsNullOrWhiteSpace(_kafka.GroupId))
        {
            throw new InvalidOperationException("Kafka:BootstrapServers, Kafka:Topic and Kafka:GroupId must be set.");
        }

        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Consume() blocks its thread. ExecuteAsync runs on the start-up thread until its first await, so the loop
    /// gets its own long-running thread. Otherwise the API would not finish starting.
    /// </summary>
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Factory.StartNew(() => Run(stoppingToken), stoppingToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private void Run(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                ConsumeUntilStopped(ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                // Whatever went wrong, the loop starts again with a fresh consumer. The API keeps running.
                Report("unexpected", "The notification consumer failed and will start again.", ex);
                Wait(RetryDelay, ct);
            }
        }
    }

    private void ConsumeUntilStopped(CancellationToken ct)
    {
        _fatal = false;
        using var consumer = BuildConsumer();
        consumer.Subscribe(_kafka.Topic);
        _logger.LogInformation("Notification consumer started: group {GroupId}, topic {Topic}", _kafka.GroupId, _kafka.Topic);

        try
        {
            while (!ct.IsCancellationRequested && !_fatal)
            {
                ConsumeResult<Ignore, string>? result;
                try
                {
                    result = consumer.Consume(PollWait);
                }
                catch (ConsumeException ex)
                {
                    // For example the topic does not exist yet. Kafka keeps looking; we wait and report it once in a while.
                    Report(ex.Error.Code.ToString(), $"Kafka reported: {ex.Error.Reason}", null);
                    Wait(PollWait, ct);
                    continue;
                }

                if (result?.Message is null)
                {
                    continue; // nothing arrived in this second; check the stop signal and ask again
                }

                if (!Handle(result, ct))
                {
                    break; // stopping
                }

                try
                {
                    consumer.Commit(result); // only now: the message is safe in Redis (or was skipped as bad)
                }
                catch (KafkaException ex)
                {
                    // The group moved on (for example a rebalance). The message may come again: this is the "at least once" price.
                    Report("commit", "Could not commit the offset; the message may be read again.", ex);
                }
            }
        }
        finally
        {
            // Close, not only Dispose: it tells Kafka "I am leaving", so the group is released at once.
            // Without it, Kafka waits for the session timeout (about 45 seconds) before it hands the partitions on.
            try { consumer.Close(); } catch (Exception ex) { _logger.LogDebug(ex, "Closing the consumer failed"); }
        }
    }

    /// <summary>
    /// True when the message is finished (saved, or bad and skipped), so the offset can be committed.
    /// False only when the app is stopping and the message was not saved: then it must NOT be committed.
    /// </summary>
    private bool Handle(ConsumeResult<Ignore, string> result, CancellationToken ct)
    {
        Notification notification;
        try
        {
            notification = NotificationJson.Parse(result.Message.Value);
        }
        catch (JsonException ex)
        {
            // A bad message will never become good. If we retried it forever, everything behind it would wait.
            _logger.LogWarning("Skipped a bad message (partition {Partition}, offset {Offset}): {Reason}. Value: {Value}",
                result.Partition.Value, result.Offset.Value, ex.Message, Shorten(result.Message.Value));
            return true;
        }

        while (!ct.IsCancellationRequested)
        {
            try
            {
                // This thread is ours and only does this, so waiting for the async call here is fine.
                _repository.AddAsync(notification, ct).GetAwaiter().GetResult();
                _logger.LogInformation("Saved notification {Id} \"{Title}\" {Severity} (partition {Partition}, offset {Offset})",
                    notification.Id, notification.Title, notification.Severity, result.Partition.Value, result.Offset.Value);
                lock (_problemsLock)
                {
                    if (_problems.Remove("redis"))
                    {
                        _logger.LogInformation("Redis is back; the consumer works again.");
                    }
                }

                PushToClients(notification, result, ct); // after the save, before the commit; never throws
                return true;
            }
            catch (RedisUnavailableException ex)
            {
                // Same message again after a pause; nothing is committed, so nothing is lost.
                Report("redis", "Redis is not available; will try the same message again.", ex.InnerException);
                Wait(RetryDelay, ct);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells every connected browser about the new message (the live toast). Best effort: Redis already has the message
    /// and is the truth, so if this fails we log a warning and go on. It must never stop the commit or the loop.
    /// </summary>
    private void PushToClients(Notification notification, ConsumeResult<Ignore, string> result, CancellationToken ct)
    {
        try
        {
            // A slow or stuck connection must not hold the consumer for long: give the push 3 seconds at most.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(PushTimeout);
            _hub.Clients.All
                .SendAsync(NotificationsHub.EventName, NotificationDto.From(notification), timeout.Token)
                .GetAwaiter().GetResult();
            _logger.LogInformation("Pushed notification {Id} to the connected clients (offset {Offset})",
                notification.Id, result.Offset.Value);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not push notification {Id} to the clients (it is saved in Redis, so it still shows in the table)",
                notification.Id);
        }
    }

    private IConsumer<Ignore, string> BuildConsumer() =>
        new ConsumerBuilder<Ignore, string>(new ConsumerConfig
            {
                BootstrapServers = _kafka.BootstrapServers,
                GroupId = _kafka.GroupId,
                // A group with no saved position starts at the oldest message, so nothing sent earlier is missed.
                AutoOffsetReset = AutoOffsetReset.Earliest,
                // We commit ourselves, after the save to Redis. Automatic commit could mark a message done before it is saved.
                EnableAutoCommit = false,
                // "localhost" on Windows is tried as ::1 first; Docker publishes on IPv4 only (same fix as the producer).
                BrokerAddressFamily = BrokerAddressFamily.V4,
                // How often a missing topic is looked for again (default is 5 minutes, too slow when the topic is auto-created).
                TopicMetadataRefreshIntervalMs = 5000
            })
            .SetErrorHandler((_, e) =>
            {
                if (e.IsFatal)
                {
                    _fatal = true;
                }

                Report(e.Code.ToString(), $"Kafka client: {e.Reason}", null);
            })
            .SetLogHandler((_, m) => _logger.LogDebug("librdkafka {Facility}: {Message}", m.Facility, m.Message))
            .SetPartitionsAssignedHandler((_, partitions) =>
                _logger.LogInformation("Consumer joined group {GroupId}; partitions assigned: {Partitions}",
                    _kafka.GroupId, string.Join(", ", partitions.Select(p => $"{p.Topic}[{p.Partition.Value}]"))))
            .SetPartitionsRevokedHandler((_, partitions) =>
                _logger.LogInformation("Partitions taken away from this consumer: {Partitions}",
                    string.Join(", ", partitions.Select(p => $"{p.Topic.ToString()}[{p.Partition.Value}]"))))
            .Build();

    /// <summary>Logs a problem. The same problem again is logged only once a minute, so a long outage does not fill the log.</summary>
    private void Report(string problem, string message, Exception? ex)
    {
        var now = Stopwatch.GetTimestamp();
        lock (_problemsLock)
        {
            if (_problems.TryGetValue(problem, out var last) && Stopwatch.GetElapsedTime(last, now) < SameProblemLogEvery)
            {
                return;
            }

            _problems[problem] = now;
        }

        _logger.LogWarning(ex, "{Message}", message);
    }

    /// <summary>Waits, but wakes up at once when the app is stopping.</summary>
    private static void Wait(TimeSpan time, CancellationToken ct) => ct.WaitHandle.WaitOne(time);

    private static string Shorten(string? text) =>
        text is null ? "(empty)" : text.Length <= 200 ? text : text[..200] + "...";
}
