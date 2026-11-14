using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>An AsyncAPI object that can preserve additional JSON fields.</summary>
public abstract record AsyncApiObject
{
    /// <summary>Gets specification extensions and other fields without a typed property.</summary>
    [JsonIgnore]
    public IReadOnlyDictionary<string, JsonElement> AdditionalFields { get; private init; } =
        ReadOnlyDictionary<string, JsonElement>.Empty;

    [JsonInclude]
    [JsonExtensionData]
    internal Dictionary<string, JsonElement>? ExtensionData
    {
        get;
        init
        {
            field = value;

            if (value is not null)
            {
                AdditionalFields = new ReadOnlyDictionary<string, JsonElement>(value);
            }
        }
    }
}
