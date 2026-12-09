using System.Text.Json;
using System.Text.Json.Serialization;
using Dashop.Api.Models;

namespace Dashop.Api.Infrastructure;

/// <summary>
/// The one JSON format of a notification in Kafka and in Redis: camelCase names, severity as a word.
/// The service writes it; the repository (GET) and the consumer read it, so they share the format and the rules.
/// </summary>
public static class NotificationJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Turns JSON text into a Notification. Throws JsonException if it is not valid JSON, a field is missing or the severity is wrong.</summary>
    public static Notification Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new JsonException("The message is empty.");
        }

        var n = JsonSerializer.Deserialize<Notification>(json, Options);
        // A valid JSON object with missing fields (for example "{}") also counts as bad.
        if (n is null || n.Id == Guid.Empty || n.Title is null || n.Body is null || n.SentBy is null
            || !Enum.IsDefined(n.Severity))
        {
            throw new JsonException("A required field is missing or wrong.");
        }

        return n;
    }
}
