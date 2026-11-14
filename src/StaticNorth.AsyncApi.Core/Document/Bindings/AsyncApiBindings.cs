using System.Collections.Immutable;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Groups protocol-specific bindings or references a reusable group of bindings.</summary>
public sealed record AsyncApiBindings : AsyncApiReferenceableObject
{
    /// <summary>Gets the bindings by protocol name.</summary>
    public ImmutableDictionary<string, AsyncApiProtocolBinding> Protocols { get; init; } =
        ImmutableDictionary<string, AsyncApiProtocolBinding>.Empty;
}
