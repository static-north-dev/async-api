using System.Buffers;
using System.Text.Json;
using System.Text.Json.Nodes;
using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator;

internal static class DocumentJson
{
    private static readonly SearchValues<char> ComponentCharacters =
        SearchValues.Create("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.-_");

    public static string RequireName(string? name, string field)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException($"AsyncAPI {field} is required.");
        }

        return name;
    }

    public static string ComponentId(string? id, string field)
    {
        var name = RequireName(id, field);

        if (name.AsSpan().ContainsAnyExcept(ComponentCharacters))
        {
            throw new InvalidOperationException($"AsyncAPI {field} '{name}' must use only ASCII letters, digits, '.', '-' or '_'.");
        }

        return name;
    }

    public static void Add<T>(Dictionary<string, T> map, string key, T value, string field)
    {
        if (!map.TryAdd(key, value))
        {
            throw new InvalidOperationException($"Duplicate AsyncAPI {field} '{key}'.");
        }
    }

    public static JsonElement Snapshot<TValue>(TValue value, JsonSerializerOptions options)
    {
        return value switch
        {
            JsonElement element => element.Clone(),
            JsonNode node => JsonSerializer.SerializeToElement(node),
            _ => JsonSerializer.SerializeToElement(value, options)
        };
    }

    public static JsonElement SnapshotObject<TValue>(TValue value, JsonSerializerOptions options, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(value, parameterName);
        var result = Snapshot(value, options);

        if (result.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("The value must serialize to a JSON object.", parameterName);
        }

        return result;
    }

    public static TModel Definition<TModel, TValue>(TValue value, JsonSerializerOptions options, string parameterName)
        where TModel : AsyncApiObject
    {
        if (value is TModel model)
        {
            return model;
        }

        var json = SnapshotObject(value, options, parameterName);
        return AsyncApiJson.ReadObject<TModel>(json);
    }

    public static AsyncApiSchema Schema<TSchema>(TSchema schema, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(schema);

        if (schema is AsyncApiSchema definition)
        {
            return definition;
        }

        var value = Snapshot(schema, options);
        PayloadSchemaExporter.ValidateSchema(value);
        return AsyncApiJson.ReadSchema(value);
    }

    public static void SetExtension<TValue>(
        ref Dictionary<string, JsonElement>? extensions,
        string name,
        TValue value,
        JsonSerializerOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!name.StartsWith("x-", StringComparison.Ordinal) || name.Length == 2 ||
            name.AsSpan(2).ContainsAnyExcept(ComponentCharacters))
        {
            throw new ArgumentException("Use an x- extension name containing letters, digits, '.', '-' or '_'.", nameof(name));
        }

        extensions ??= new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        extensions[name] = Snapshot(value, options);
    }

    public static Dictionary<string, JsonElement>? CopyExtensions(Dictionary<string, JsonElement>? extensions)
    {
        return extensions is null ? null : new Dictionary<string, JsonElement>(extensions, StringComparer.Ordinal);
    }

    public static string PointerToken(string value)
    {
        var escaped = value
            .Replace("~", "~0", StringComparison.Ordinal)
            .Replace("/", "~1", StringComparison.Ordinal);
        return Uri.EscapeDataString(escaped);
    }
}
