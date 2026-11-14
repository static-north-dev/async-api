using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes a server or a reference to it.</summary>
public sealed record AsyncApiServer : AsyncApiReferenceableObject
{
    /// <summary>Gets the server host.</summary>
    public string? Host { get; init; }

    /// <summary>Gets the protocol name.</summary>
    public string? Protocol { get; init; }

    /// <summary>Gets the protocol version.</summary>
    public string? ProtocolVersion { get; init; }

    /// <summary>Gets the path relative to the host.</summary>
    public string? Pathname { get; init; }

    /// <summary>Gets the short title.</summary>
    public string? Title { get; init; }

    /// <summary>Gets the short summary.</summary>
    public string? Summary { get; init; }

    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the server variables and references by name.</summary>
    public ImmutableDictionary<string, AsyncApiServerVariable>? Variables { get; init; }

    /// <summary>Gets the security schemes and references.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiSecurityScheme> Security { get; init; }

    /// <summary>Gets the tags in document order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiTag> Tags { get; init; }

    /// <summary>Gets the external documentation or its reference.</summary>
    public AsyncApiExternalDocumentation? ExternalDocs { get; init; }

    /// <summary>Gets the protocol-specific bindings or their reference.</summary>
    public AsyncApiBindings? Bindings { get; init; }
}
