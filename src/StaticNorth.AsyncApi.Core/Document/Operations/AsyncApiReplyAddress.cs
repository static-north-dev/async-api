namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes how to compute a reply address or a reference to that definition.</summary>
public sealed record AsyncApiReplyAddress : AsyncApiReferenceableObject
{
    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the runtime expression identifying the value.</summary>
    public string? Location { get; init; }
}
