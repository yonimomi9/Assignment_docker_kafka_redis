using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Dashop.Api.Models;

namespace Dashop.Api.Dtos;

/// <summary>Body of POST /api/messages and PUT /api/messages/{id}. The id and the time are set by the server.</summary>
public sealed class SaveMessageRequest
{
    // Text, not the enum, for the same reason as the notification severity: a wrong value gets our own message,
    // and a number like 3 is not accepted as a type. null is allowed here so only [Required] reports it.
    [Required(ErrorMessage = "type is required.")]
    [AllowedValues(nameof(MessageType.StationReleased), nameof(MessageType.StationsBlocked), nameof(MessageType.User),
        nameof(MessageType.Segment), nameof(MessageType.Error), nameof(MessageType.Success), null,
        ErrorMessage = "type must be StationReleased, StationsBlocked, User, Segment, Error or Success.")]
    [JsonConverter(typeof(AnyValueAsTextConverter))]
    public string? Type { get; init; }

    [Required(ErrorMessage = "text is required.")]
    [StringLength(500, ErrorMessage = "text can have at most 500 characters.")]
    public string Text { get; init; } = string.Empty;
}
