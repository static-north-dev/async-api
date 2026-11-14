using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Reads and writes AsyncAPI documents as UTF-8 JSON.</summary>
public static class AsyncApiJson
{
    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    /// <summary>The AsyncAPI specification version accepted by the reader.</summary>
    public const string SupportedVersion = "3.1.0";

    /// <summary>Reads an AsyncAPI document from UTF-8 JSON.</summary>
    /// <param name="utf8Json">The complete JSON document.</param>
    /// <returns>A typed document that owns its unmodeled JSON values.</returns>
    /// <remarks>Checks the specification version and basic document structure. References retain their original targets.</remarks>
    /// <exception cref="JsonException">The input is invalid JSON, has an unsupported specification version, or has an invalid document structure.</exception>
    public static AsyncApiDocument Read(ReadOnlyMemory<byte> utf8Json)
    {
        var options = new JsonDocumentOptions { AllowDuplicateProperties = false };
        using var document = JsonDocument.Parse(utf8Json, options);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The AsyncAPI document root must be an object.");
        }

        var version = ReadRequiredString(root, "asyncapi", "asyncapi");

        if (version != SupportedVersion)
        {
            throw new JsonException($"AsyncAPI version '{version}' is unsupported. Expected '{SupportedVersion}'.");
        }

        if (!root.TryGetProperty("info", out var info) || info.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The required AsyncAPI 'info' field must be an object.");
        }

        ValidateOptionalObject(root, "servers");
        ValidateOptionalObject(root, "channels");
        ValidateOptionalObject(root, "operations");
        ValidateOptionalObject(root, "components");

        ReadRequiredString(info, "title", "info.title");
        ReadRequiredString(info, "version", "info.version");

        return ReadObject<AsyncApiDocument>(root);
    }

    /// <summary>Serializes a document as UTF-8 JSON with object properties ordered by name.</summary>
    /// <param name="document">The document to serialize.</param>
    /// <returns>A new byte array containing the serialized document.</returns>
    public static byte[] Write(AsyncApiDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var root = JsonSerializer.SerializeToElement(document, SerializerOptions);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            WriteElement(writer, root);
        }

        return buffer.WrittenSpan.ToArray();
    }

    internal static T ReadObject<T>(JsonElement value) where T : AsyncApiObject
    {
        return value.Deserialize<T>(SerializerOptions)
            ?? throw new JsonException("An AsyncAPI definition must be an object.");
    }

    internal static AsyncApiSchema ReadSchema(JsonElement value)
    {
        return AsyncApiSchemaConverter.FromElement(value);
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            AllowDuplicateProperties = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
            TypeInfoResolver = AsyncApiJsonContext.Default.WithAddedModifier(static typeInfo =>
            {
                if (typeInfo.Type == typeof(AsyncApiChannel))
                {
                    var address = typeInfo.Properties.Single(static property => property.Name == "address");
                    address.ShouldSerialize = static (channel, _) => ((AsyncApiChannel)channel).HasAddress;
                }
            })
        };

        options.Converters.Add(new AsyncApiOperationActionConverter());
        options.Converters.Add(new AsyncApiBindingsConverter());
        options.Converters.Add(new AsyncApiSchemaConverter());
        options.MakeReadOnly();
        return options;
    }

    private static string ReadRequiredString(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
        {
            throw new JsonException($"The required AsyncAPI '{path}' field must be a string.");
        }

        return value.GetString()!;
    }

    private static void ValidateOptionalObject(JsonElement root, string name)
    {
        if (root.TryGetProperty(name, out var section) && section.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException($"The AsyncAPI '{name}' field must be an object.");
        }
    }

    private static void WriteElement(Utf8JsonWriter writer, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                {
                    writer.WriteStartObject();
                    var properties = element
                        .EnumerateObject()
                        .OrderBy(property => property.Name, StringComparer.Ordinal);

                    foreach (var property in properties)
                    {
                        writer.WritePropertyName(property.Name);
                        WriteElement(writer, property.Value);
                    }

                    writer.WriteEndObject();
                    break;
                }
            case JsonValueKind.Array:
                {
                    writer.WriteStartArray();

                    foreach (var item in element.EnumerateArray())
                    {
                        WriteElement(writer, item);
                    }

                    writer.WriteEndArray();
                    break;
                }
            default:
                {
                    element.WriteTo(writer);
                    break;
                }
        }
    }
}
