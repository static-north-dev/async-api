using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes metadata shared by messages or a reference to it.</summary>
public record AsyncApiMessageTrait : AsyncApiReferenceableObject
{
    /// <summary>Gets the name.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the short title.</summary>
    public string? Title { get; init; }

    /// <summary>Gets the short summary.</summary>
    public string? Summary { get; init; }

    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the message content type.</summary>
    public string? ContentType { get; init; }

    /// <summary>Gets the indicator for whether the message is deprecated.</summary>
    public bool? Deprecated { get; init; }

    /// <summary>Gets the header schema in its declared schema format.</summary>
    public AsyncApiSchema? Headers { get; init; }

    /// <summary>Gets the correlation ID definition or its reference.</summary>
    public AsyncApiCorrelationId? CorrelationId { get; init; }

    /// <summary>Gets the message examples in document order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiMessageExample> Examples { get; init; }

    /// <summary>Gets the tags in document order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiTag> Tags { get; init; }

    /// <summary>Gets the external documentation or its reference.</summary>
    public AsyncApiExternalDocumentation? ExternalDocs { get; init; }

    /// <summary>Gets the protocol-specific bindings or their reference.</summary>
    public AsyncApiBindings? Bindings { get; init; }
}
