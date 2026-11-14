namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes the license for an API.</summary>
public sealed record AsyncApiLicense : AsyncApiObject
{
    /// <summary>Gets the name.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the license URL.</summary>
    public string? Url { get; init; }
}
