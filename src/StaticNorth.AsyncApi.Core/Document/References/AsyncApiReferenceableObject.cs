using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>An AsyncAPI object slot that can contain an inline definition or a reference.</summary>
public abstract record AsyncApiReferenceableObject : AsyncApiObject
{
    /// <summary>Gets the URI reference when this slot points to a definition elsewhere.</summary>
    [JsonPropertyName("$ref")]
    public string? Reference { get; init; }
}
