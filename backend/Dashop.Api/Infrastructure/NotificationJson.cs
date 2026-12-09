using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dashop.Api.Infrastructure;

/// <summary>
/// The one JSON format of a notification in Kafka and in Redis: camelCase names, severity as a word.
/// The service writes it, the repository (and later the consumer) reads it, so they must share it.
/// </summary>
public static class NotificationJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
