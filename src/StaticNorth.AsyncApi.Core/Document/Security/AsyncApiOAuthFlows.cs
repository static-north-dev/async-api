namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes the supported OAuth 2.0 flows.</summary>
public sealed record AsyncApiOAuthFlows : AsyncApiObject
{
    /// <summary>Gets the authorization code flow.</summary>
    public AsyncApiOAuthFlow? AuthorizationCode { get; init; }

    /// <summary>Gets the client credentials flow.</summary>
    public AsyncApiOAuthFlow? ClientCredentials { get; init; }

    /// <summary>Gets the implicit flow.</summary>
    public AsyncApiOAuthFlow? Implicit { get; init; }

    /// <summary>Gets the resource owner password flow.</summary>
    public AsyncApiOAuthFlow? Password { get; init; }
}
