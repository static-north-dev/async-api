using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes the API identified by an AsyncAPI document.</summary>
/// <param name="Title">The title of the API.</param>
/// <param name="Version">The version of the API.</param>
public sealed record AsyncApiInfo(string Title, string Version) : AsyncApiObject
{
    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the terms of service URL.</summary>
    public string? TermsOfService { get; init; }

    /// <summary>Gets the contact information.</summary>
    public AsyncApiContact? Contact { get; init; }

    /// <summary>Gets the license information.</summary>
    public AsyncApiLicense? License { get; init; }

    /// <summary>Gets the tags in document order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<AsyncApiTag> Tags { get; init; }

    /// <summary>Gets the external documentation or its reference.</summary>
    public AsyncApiExternalDocumentation? ExternalDocs { get; init; }
}
