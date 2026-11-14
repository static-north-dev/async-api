using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace StaticNorth.AsyncApi.Core;

internal sealed class ExampleValue(JsonElement json)
{
    private object? _value;

    internal JsonElement Json { get; } = json;

    internal object? Value
    {
        get
        {
            if (Json.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            var existing = Volatile.Read(ref _value);

            if (existing is not null)
            {
                return existing;
            }

            var value = ReadValue(Json);
            return Interlocked.CompareExchange(ref _value, value, null) ?? value;
        }
    }

    private static object? ReadValue(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Object => ReadObject(value),
            JsonValueKind.Array => ReadArray(value),
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => ReadNumber(value),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }

    private static ImmutableDictionary<string, object?> ReadObject(JsonElement value)
    {
        var properties = ImmutableDictionary.CreateBuilder<string, object?>(StringComparer.Ordinal);

        foreach (var property in value.EnumerateObject())
        {
            properties[property.Name] = ReadValue(property.Value);
        }

        return properties.ToImmutable();
    }

    private static ImmutableArray<object?> ReadArray(JsonElement value)
    {
        var items = ImmutableArray.CreateBuilder<object?>(value.GetArrayLength());

        foreach (var item in value.EnumerateArray())
        {
            items.Add(ReadValue(item));
        }

        return items.MoveToImmutable();
    }

    private static object ReadNumber(JsonElement value)
    {
        if (value.TryGetInt64(out var signed))
        {
            return signed;
        }

        if (value.TryGetUInt64(out var unsigned))
        {
            return unsigned;
        }

        if (value.TryGetDecimal(out var precise))
        {
            if (precise == 0 && value.TryGetDouble(out var small) && small != 0)
            {
                return small;
            }

            return precise;
        }

        var text = value.GetRawText();

        if (!text.AsSpan().ContainsAny('.', 'e', 'E') &&
            BigInteger.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var big))
        {
            return big;
        }

        if (value.TryGetDouble(out var approximate) && double.IsFinite(approximate))
        {
            return approximate;
        }

        return text;
    }
}
