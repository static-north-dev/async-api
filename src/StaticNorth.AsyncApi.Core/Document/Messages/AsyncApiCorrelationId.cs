namespace StaticNorth.AsyncApi.Core;

/// <summary>Identifies a correlation ID in a message or references that definition.</summary>
public sealed record AsyncApiCorrelationId : AsyncApiReferenceableObject
{
    /// <summary>Gets the description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the runtime expression identifying the value.</summary>
    public string? Location { get; init; }
}
