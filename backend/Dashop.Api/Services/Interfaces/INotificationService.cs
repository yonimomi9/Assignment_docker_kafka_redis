using Dashop.Api.Dtos;

namespace Dashop.Api.Services.Interfaces;

public interface INotificationService
{
    /// <summary>
    /// Builds the full notification (new id, current time, <paramref name="sentBy"/>), sends it to Kafka and returns it.
    /// </summary>
    Task<NotificationDto> SendAsync(CreateNotificationRequest request, string sentBy, CancellationToken ct = default);
}
