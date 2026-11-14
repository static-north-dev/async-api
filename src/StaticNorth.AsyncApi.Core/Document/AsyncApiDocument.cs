using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Represents an AsyncAPI document and its typed definitions.</summary>
public sealed record AsyncApiDocument : AsyncApiObject
{
    /// <summary>Gets the version of the AsyncAPI specification used by this document.</summary>
    [JsonPropertyName("asyncapi")]
    public string SpecificationVersion { get; init; } = AsyncApiJson.SupportedVersion;

    /// <summary>Gets the unique identifier of the described application.</summary>
    public string? Id { get; init; }

    /// <summary>Gets the metadata for the described application.</summary>
    public required AsyncApiInfo Info { get; init; }

    /// <summary>Gets the default media type used by messages.</summary>
    public string? DefaultContentType { get; init; }

    /// <summary>Gets the servers and references by ID, if declared.</summary>
    public ImmutableDictionary<string, AsyncApiServer>? Servers { get; init; }

    /// <summary>Gets the channels and references by ID, if declared.</summary>
    public ImmutableDictionary<string, AsyncApiChannel>? Channels { get; init; }

    /// <summary>Gets the operations and references by ID, if declared.</summary>
    public ImmutableDictionary<string, AsyncApiOperation>? Operations { get; init; }

    /// <summary>Gets the reusable component definitions, if declared.</summary>
    public AsyncApiComponents? Components { get; init; }
}
