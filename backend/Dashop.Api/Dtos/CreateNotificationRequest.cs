using System.ComponentModel.DataAnnotations;
using Dashop.Api.Models;

namespace Dashop.Api.Dtos;

/// <summary>
/// Body of POST /api/notifications: only what the admin writes. The id, the time and the sender are not here
/// on purpose: the server sets them, so a client cannot fake them (extra fields in the JSON are ignored).
/// </summary>
public sealed class CreateNotificationRequest
{
    [Required(ErrorMessage = "title is required.")]
    [StringLength(100, ErrorMessage = "title can have at most 100 characters.")]
    public string Title { get; init; } = string.Empty;

    [Required(ErrorMessage = "body is required.")]
    [StringLength(1000, ErrorMessage = "body can have at most 1000 characters.")]
    public string Body { get; init; } = string.Empty;

    // Nullable so a missing severity is an error, not a silent "Info" (the first enum value).
    [Required(ErrorMessage = "severity is required.")]
    [EnumDataType(typeof(NotificationSeverity), ErrorMessage = "severity must be Info, Warning or Critical.")]
    public NotificationSeverity? Severity { get; init; }
}
