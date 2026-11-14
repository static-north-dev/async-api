using System.Collections.Immutable;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Contains reusable definitions shared within an AsyncAPI document.</summary>
public sealed record AsyncApiComponents : AsyncApiObject
{
    /// <summary>Gets the server definitions and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiServer>? Servers { get; init; }

    /// <summary>Gets the channel definitions and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiChannel>? Channels { get; init; }

    /// <summary>Gets the operation definitions and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiOperation>? Operations { get; init; }

    /// <summary>Gets the message definitions and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiMessage>? Messages { get; init; }

    /// <summary>Gets the schemas in their declared schema formats by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiSchema>? Schemas { get; init; }

    /// <summary>Gets the security schemes and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiSecurityScheme>? SecuritySchemes { get; init; }

    /// <summary>Gets the server variables and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiServerVariable>? ServerVariables { get; init; }

    /// <summary>Gets the channel parameters and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiParameter>? Parameters { get; init; }

    /// <summary>Gets the correlation IDs and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiCorrelationId>? CorrelationIds { get; init; }

    /// <summary>Gets the operation replies and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiOperationReply>? Replies { get; init; }

    /// <summary>Gets the reply addresses and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiReplyAddress>? ReplyAddresses { get; init; }

    /// <summary>Gets the external documentation and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiExternalDocumentation>? ExternalDocs { get; init; }

    /// <summary>Gets the tags and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiTag>? Tags { get; init; }

    /// <summary>Gets the operation traits and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiOperationTrait>? OperationTraits { get; init; }

    /// <summary>Gets the message traits and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiMessageTrait>? MessageTraits { get; init; }

    /// <summary>Gets the server protocol bindings and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiBindings>? ServerBindings { get; init; }

    /// <summary>Gets the channel protocol bindings and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiBindings>? ChannelBindings { get; init; }

    /// <summary>Gets the operation protocol bindings and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiBindings>? OperationBindings { get; init; }

    /// <summary>Gets the message protocol bindings and references by component ID.</summary>
    public ImmutableDictionary<string, AsyncApiBindings>? MessageBindings { get; init; }
}
