using System.Text.Json;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

internal sealed class AsyncApiSchemaConverter : JsonConverter<AsyncApiSchema>
{
    public override bool HandleNull => true;

    public override AsyncApiSchema Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = JsonElement.ParseValue(ref reader);
        return FromElement(value);
    }

    internal static AsyncApiSchema FromElement(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            return new AsyncApiSchema { Definition = value };
        }

        if (value.TryGetProperty("schema", out var body))
        {
            var format = value.TryGetProperty("schemaFormat", out var metadata) && metadata.ValueKind == JsonValueKind.String
                ? metadata.GetString()
                : null;
            return new AsyncApiSchema
            {
                Definition = body,
                Format = format,
                IsMultiFormat = true,
                ExtensionData = GetAdditionalFields(value, "schema", format is null ? null : "schemaFormat")
            };
        }

        if (value.TryGetProperty("$ref", out var target) && target.ValueKind == JsonValueKind.String)
        {
            return new AsyncApiSchema
            {
                Reference = target.GetString(),
                ExtensionData = GetAdditionalFields(value, "$ref")
            };
        }

        return new AsyncApiSchema { Definition = value };
    }

    public override void Write(Utf8JsonWriter writer, AsyncApiSchema value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        if (!value.IsMultiFormat && value.Reference is null)
        {
            value.Definition.WriteTo(writer);
            return;
        }

        writer.WriteStartObject();

        if (value.Reference is { } reference)
        {
            writer.WriteString("$ref", reference);
        }

        if (value.IsMultiFormat)
        {
            if (value.Format is { } format)
            {
                writer.WriteString("schemaFormat", format);
            }

            writer.WritePropertyName("schema");
            value.Definition.WriteTo(writer);
        }

        foreach (var (name, property) in value.AdditionalFields)
        {
            writer.WritePropertyName(name);
            property.WriteTo(writer);
        }

        writer.WriteEndObject();
    }

    private static Dictionary<string, JsonElement>? GetAdditionalFields(
        JsonElement value,
        string firstField,
        string? secondField = null)
    {
        Dictionary<string, JsonElement>? additional = null;

        foreach (var property in value.EnumerateObject())
        {
            if (property.NameEquals(firstField) || (secondField is not null && property.NameEquals(secondField)))
            {
                continue;
            }

            additional ??= new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            additional.Add(property.Name, property.Value);
        }

        return additional;
    }
}
