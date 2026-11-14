namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes a tag or a reference to it.</summary>
public sealed record AsyncApiTag : AsyncApiReferenceableObject
{
    /// <summary>Gets the name.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the external documentation or its reference.</summary>
    public AsyncApiExternalDocumentation? ExternalDocs { get; init; }
}
