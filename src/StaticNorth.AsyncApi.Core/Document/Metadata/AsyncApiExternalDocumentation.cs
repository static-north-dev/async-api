namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes external documentation or a reference to it.</summary>
public sealed record AsyncApiExternalDocumentation : AsyncApiReferenceableObject
{
    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the documentation URL.</summary>
    public string? Url { get; init; }
}
