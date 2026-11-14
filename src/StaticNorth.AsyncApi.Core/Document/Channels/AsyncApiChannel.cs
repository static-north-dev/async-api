using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes a communication channel or a reference to it.</summary>
public sealed record AsyncApiChannel : AsyncApiReferenceableObject
{
    private readonly string? _address;

    /// <summary>Gets the address or address template, if known.</summary>
    public string? Address
    {
        get => _address;
        init
        {
            _address = value;
            HasAddress = true;
        }
    }

    /// <summary>Gets a value indicating whether the address is present, including an explicit null.</summary>
    [JsonIgnore]
    public bool HasAddress { get; internal init; }

    /// <summary>Gets the short title.</summary>
    public string? Title { get; init; }

    /// <summary>Gets the short summary.</summary>
    public string? Summary { get; init; }

    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the channel-local message definitions and references by key.</summary>
    public ImmutableDictionary<string, AsyncApiMessage>? Messages { get; init; }

    /// <summary>Gets the parameters and references by address parameter name.</summary>
    public ImmutableDictionary<string, AsyncApiParameter>? Parameters { get; init; }

    /// <summary>Gets the server references.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiReference> Servers { get; init; }

    /// <summary>Gets the tags in document order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiTag> Tags { get; init; }

    /// <summary>Gets the external documentation or its reference.</summary>
    public AsyncApiExternalDocumentation? ExternalDocs { get; init; }

    /// <summary>Gets the protocol-specific bindings or their reference.</summary>
    public AsyncApiBindings? Bindings { get; init; }
}
