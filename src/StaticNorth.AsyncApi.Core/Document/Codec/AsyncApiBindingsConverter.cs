using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

internal sealed class AsyncApiBindingsConverter : JsonConverter<AsyncApiBindings>
{
    public override AsyncApiBindings Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = JsonElement.ParseValue(ref reader);
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("AsyncAPI bindings must be an object.");
        }

        var reference = value.TryGetProperty("$ref", out var target) && target.ValueKind == JsonValueKind.String
            ? target.GetString()
            : null;
        ImmutableDictionary<string, AsyncApiProtocolBinding>.Builder? protocols = null;
        Dictionary<string, JsonElement>? additional = null;

        foreach (var property in value.EnumerateObject())
        {
            if (property.NameEquals("$ref") && reference is not null)
            {
                continue;
            }

            var name = property.Name;

            if (reference is null &&
                property.Value.ValueKind == JsonValueKind.Object &&
                !name.StartsWith("x-", StringComparison.Ordinal))
            {
                var binding = property.Value.Deserialize<AsyncApiProtocolBinding>(options)!;
                protocols ??= ImmutableDictionary.CreateBuilder<string, AsyncApiProtocolBinding>(StringComparer.Ordinal);
                protocols.Add(name, binding);
            }
            else
            {
                additional ??= new Dictionary<string, JsonElement>(StringComparer.Ordinal);
                additional.Add(name, property.Value);
            }
        }

        return new AsyncApiBindings
        {
            Reference = reference,
            Protocols = protocols?.ToImmutable() ?? ImmutableDictionary<string, AsyncApiProtocolBinding>.Empty,
            ExtensionData = additional
        };
    }

    public override void Write(Utf8JsonWriter writer, AsyncApiBindings value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        if (value.Reference is { } reference)
        {
            writer.WriteString("$ref", reference);
        }

        foreach (var (name, binding) in value.Protocols)
        {
            writer.WritePropertyName(name);
            JsonSerializer.Serialize(writer, binding, options);
        }

        foreach (var (name, property) in value.AdditionalFields)
        {
            writer.WritePropertyName(name);
            property.WriteTo(writer);
        }

        writer.WriteEndObject();
    }
}
