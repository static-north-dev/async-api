using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes a channel address parameter or a reference to it.</summary>
public sealed record AsyncApiParameter : AsyncApiReferenceableObject
{
    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the runtime expression identifying the value.</summary>
    public string? Location { get; init; }

    /// <summary>Gets the allowed values.</summary>
    [JsonPropertyName("enum")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<string> AllowedValues { get; init; }

    /// <summary>Gets the default value.</summary>
    public string? Default { get; init; }

    /// <summary>Gets the example values.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<string> Examples { get; init; }
}
