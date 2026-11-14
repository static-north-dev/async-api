using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes an operation or a reference to it.</summary>
public sealed record AsyncApiOperation : AsyncApiOperationTrait
{
    /// <summary>Gets the operation direction from the documented application’s perspective.</summary>
    public AsyncApiOperationAction? Action { get; init; }

    /// <summary>Gets the channel reference.</summary>
    public AsyncApiReference? Channel { get; init; }

    /// <summary>Gets the references to messages on the operation’s channel.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiReference> Messages { get; init; }

    /// <summary>Gets the reply definition or its reference.</summary>
    public AsyncApiOperationReply? Reply { get; init; }

    /// <summary>Gets the operation traits and references in application order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiOperationTrait> Traits { get; init; }
}
