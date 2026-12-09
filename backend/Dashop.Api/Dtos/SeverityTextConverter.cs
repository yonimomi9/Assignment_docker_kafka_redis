using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dashop.Api.Dtos;

/// <summary>
/// Reads the severity of a notification request as text, whatever the JSON value is (a word, a number, an object).
/// So a wrong value always reaches the validation, which answers with our own message, instead of failing inside the
/// JSON reader with an internal one ("could not be converted to System.String").
/// </summary>
public sealed class SeverityTextConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return reader.GetString();
            case JsonTokenType.Number:
            case JsonTokenType.True:
            case JsonTokenType.False:
                return Encoding.UTF8.GetString(reader.ValueSpan);
            default: // an object or an array: skip it and let the validation reject the placeholder
                reader.Skip();
                return "(not a word)";
        }
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
