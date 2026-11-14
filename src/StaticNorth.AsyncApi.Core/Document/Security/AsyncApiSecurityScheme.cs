using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes a security scheme or a reference to it.</summary>
public sealed record AsyncApiSecurityScheme : AsyncApiReferenceableObject
{
    /// <summary>Gets the security scheme type.</summary>
    public string? Type { get; init; }

    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the name.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the API key location.</summary>
    [JsonPropertyName("in")]
    public string? Location { get; init; }

    /// <summary>Gets the HTTP authorization scheme.</summary>
    public string? Scheme { get; init; }

    /// <summary>Gets the bearer token format.</summary>
    public string? BearerFormat { get; init; }

    /// <summary>Gets the OpenID Connect discovery URL.</summary>
    public string? OpenIdConnectUrl { get; init; }

    /// <summary>Gets the requested scope names.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<string> Scopes { get; init; }

    /// <summary>Gets the supported OAuth 2.0 flows.</summary>
    public AsyncApiOAuthFlows? Flows { get; init; }
}
