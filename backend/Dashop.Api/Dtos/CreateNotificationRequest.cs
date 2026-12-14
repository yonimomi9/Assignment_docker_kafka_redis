using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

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

    // Text, not the enum, on purpose: a wrong value then fails this check with our message, and not inside the JSON
    // reader with an internal one. Keep the three words in step with NotificationSeverity (the service parses them).
    // null is allowed here only so that [Required] alone reports a missing severity.
    [Required(ErrorMessage = "severity is required.")]
    [AllowedValues("Info", "Warning", "Critical", null, ErrorMessage = "severity must be Info, Warning or Critical.")]
    [JsonConverter(typeof(AnyValueAsTextConverter))]
    public string? Severity { get; init; }
}
