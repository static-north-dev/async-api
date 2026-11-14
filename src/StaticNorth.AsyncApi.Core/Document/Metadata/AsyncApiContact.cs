namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes the contact for an API.</summary>
public sealed record AsyncApiContact : AsyncApiObject
{
    /// <summary>Gets the name.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the contact URL.</summary>
    public string? Url { get; init; }

    /// <summary>Gets the contact email address.</summary>
    public string? Email { get; init; }
}
