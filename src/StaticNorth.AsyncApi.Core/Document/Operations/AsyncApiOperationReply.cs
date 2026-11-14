using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes the reply to an operation or a reference to it.</summary>
public sealed record AsyncApiOperationReply : AsyncApiReferenceableObject
{
    /// <summary>Gets the reply address or its reference.</summary>
    public AsyncApiReplyAddress? Address { get; init; }

    /// <summary>Gets the reply channel reference.</summary>
    public AsyncApiReference? Channel { get; init; }

    /// <summary>Gets the references to reply messages.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiReference> Messages { get; init; }
}
