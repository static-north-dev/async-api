using System.Collections.Immutable;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes an OAuth 2.0 flow.</summary>
public sealed record AsyncApiOAuthFlow : AsyncApiObject
{
    /// <summary>Gets the authorization URL.</summary>
    public string? AuthorizationUrl { get; init; }

    /// <summary>Gets the token URL.</summary>
    public string? TokenUrl { get; init; }

    /// <summary>Gets the refresh URL.</summary>
    public string? RefreshUrl { get; init; }

    /// <summary>Gets the descriptions of available scopes by name.</summary>
    public ImmutableDictionary<string, string>? AvailableScopes { get; init; }
}
