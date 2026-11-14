using System.Text.Json;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Provides an example message.</summary>
public sealed record AsyncApiMessageExample : AsyncApiObject
{
    private readonly ExampleValue? _headers;
    private readonly ExampleValue? _payload;

    /// <summary>Gets the name.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the short summary.</summary>
    public string? Summary { get; init; }

    /// <summary>Gets the example header values by name as C# values.</summary>
    [JsonIgnore]
    public IReadOnlyDictionary<string, object?>? Headers
    {
        get => (IReadOnlyDictionary<string, object?>?)_headers?.Value;
        init => _headers = value is null ? null : new ExampleValue(JsonSerializer.SerializeToElement(value));
    }

    /// <summary>Gets the example payload as a C# scalar, an immutable array, or a read-only dictionary.</summary>
    /// <remarks>Assigning a C# value captures a snapshot of its serialized shape.</remarks>
    [JsonIgnore]
    public object? Payload
    {
        get => _payload?.Value;
        init => _payload = new ExampleValue(JsonSerializer.SerializeToElement(value));
    }

    /// <summary>Gets whether a payload was supplied, including an explicit null.</summary>
    [JsonIgnore]
    public bool HasPayload => _payload is not null;

    [JsonInclude]
    [JsonPropertyName("headers")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    internal JsonElement HeadersJson
    {
        get => _headers?.Json ?? default;
        init
        {
            if (value.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null or JsonValueKind.Object))
            {
                throw new JsonException("AsyncAPI example headers must be an object.");
            }

            _headers = value.ValueKind == JsonValueKind.Undefined ? null : new ExampleValue(value);
        }
    }

    [JsonInclude]
    [JsonPropertyName("payload")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    internal JsonElement PayloadJson
    {
        get => _payload?.Json ?? default;
        init => _payload = value.ValueKind == JsonValueKind.Undefined ? null : new ExampleValue(value);
    }
}
