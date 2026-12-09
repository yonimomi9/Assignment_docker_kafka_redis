using System.Text.Json;
using Dashop.Api.Dtos;
using Dashop.Api.Infrastructure;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services.Interfaces;

namespace Dashop.Api.Services;

public sealed class NotificationService : INotificationService
{
    private readonly IKafkaProducer _producer;
    private readonly INotificationRepository _repository;
    private readonly TimeProvider _time;

    public NotificationService(IKafkaProducer producer, INotificationRepository repository, TimeProvider time)
    {
        _producer = producer;
        _repository = repository;
        _time = time;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetLatestAsync(CancellationToken ct = default)
    {
        var notifications = await _repository.GetLatestAsync(ct);
        return notifications.Select(NotificationDto.From).ToList();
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

        await _producer.SendAsync(JsonSerializer.Serialize(notification, NotificationJson.Options), ct);
        return NotificationDto.From(notification);
    }
}
