using System.Text.Json;
using System.Text.Json.Serialization;
using Dashop.Api.Dtos;
using Dashop.Api.Infrastructure;
using Dashop.Api.Models;
using Dashop.Api.Services.Interfaces;

namespace Dashop.Api.Services;

public sealed class NotificationService : INotificationService
{
    // camelCase names and severity as a word: {"id":...,"severity":"Info",...}
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IKafkaProducer _producer;
    private readonly TimeProvider _time;

    public NotificationService(IKafkaProducer producer, TimeProvider time)
    {
        _producer = producer;
        _time = time;
    }

    public async Task<NotificationDto> SendAsync(CreateNotificationRequest request, string sentBy, CancellationToken ct = default)
    {
        // Everything except title, body and severity is decided here, never taken from the client.
        var notification = new Notification(
            Guid.NewGuid(),
            request.Title.Trim(),
            request.Body.Trim(),
            Enum.Parse<NotificationSeverity>(request.Severity!), // already checked: one of the three words
            _time.GetUtcNow(),
            sentBy);

        await _producer.SendAsync(JsonSerializer.Serialize(notification, Json), ct);
        return NotificationDto.From(notification);
    }
}
