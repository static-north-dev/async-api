namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes a protocol binding. Protocol-specific settings are available in <see cref="AsyncApiObject.AdditionalFields"/>.</summary>
public sealed record AsyncApiProtocolBinding : AsyncApiObject
{
    /// <summary>Gets the declared binding version.</summary>
    public string? BindingVersion { get; init; }
}
