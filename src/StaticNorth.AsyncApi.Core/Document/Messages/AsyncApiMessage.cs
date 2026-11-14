using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes a message or a reference to it.</summary>
public sealed record AsyncApiMessage : AsyncApiMessageTrait
{
    /// <summary>Gets the payload schema in its declared schema format.</summary>
    public AsyncApiSchema? Payload { get; init; }

    /// <summary>Gets the message traits and references in application order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiMessageTrait> Traits { get; init; }
}
