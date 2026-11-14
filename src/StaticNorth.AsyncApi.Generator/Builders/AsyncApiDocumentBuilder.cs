using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator;

/// <summary>Builds an AsyncAPI document from registered message, channel, and operation definitions.</summary>
public sealed class AsyncApiDocumentBuilder
{
    private readonly Action<IDocumentBuilder> _configure;
    private readonly JsonSerializerOptions _serializerOptions;
    private readonly List<Action<DocumentBuilder>> _messages = [];
    private readonly List<Func<IAsyncApiChannelDefinition>> _channels = [];
    private readonly List<Func<IAsyncApiOperationDefinition>> _operations = [];

    /// <summary>Creates a builder with the document configuration to run on each build.</summary>
    /// <param name="configure">The callback that sets document metadata and components.</param>
    /// <param name="serializerOptions">Optional settings for schema inference and example serialization. The builder takes a copy when settings are supplied.</param>
    public AsyncApiDocumentBuilder(Action<IDocumentBuilder> configure, JsonSerializerOptions? serializerOptions = null)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _configure = configure;
        _serializerOptions = serializerOptions is null
            ? new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                RespectNullableAnnotations = true,
                RespectRequiredConstructorParameters = true
            }
            : new JsonSerializerOptions(serializerOptions);
        _serializerOptions.TypeInfoResolver ??= new DefaultJsonTypeInfoResolver();
        _serializerOptions.MakeReadOnly();
    }

    /// <summary>Registers a reusable message definition.</summary>
    /// <typeparam name="TMessage">The payload type used for schema inference and examples.</typeparam>
    /// <param name="create">The factory that supplies the definition for each build.</param>
    /// <returns>This builder.</returns>
    public AsyncApiDocumentBuilder AddMessage<TMessage>(Func<IAsyncApiMessageDefinition<TMessage>> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _messages.Add(document =>
        {
            var definition = CreateDefinition(create);
            var message = new MessageBuilder<TMessage>(_serializerOptions);
            definition.Configure(message);
            message.AddTo(document);
        });
        return this;
    }

    /// <summary>Registers a channel definition.</summary>
    /// <param name="create">The factory that supplies the definition for each build.</param>
    /// <returns>This builder.</returns>
    public AsyncApiDocumentBuilder AddChannel(Func<IAsyncApiChannelDefinition> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _channels.Add(create);
        return this;
    }

    /// <summary>Registers an operation definition.</summary>
    /// <param name="create">The factory that supplies the definition for each build.</param>
    /// <returns>This builder.</returns>
    public AsyncApiDocumentBuilder AddOperation(Func<IAsyncApiOperationDefinition> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _operations.Add(create);
        return this;
    }

    /// <summary>Runs the registered definitions and builds a fresh document.</summary>
    /// <returns>The assembled document with its builder-authored references validated.</returns>
    /// <exception cref="InvalidOperationException">A factory returns null or the definitions contain missing, duplicate, or inconsistent declarations.</exception>
    /// <exception cref="NotSupportedException">A payload or header schema cannot be inferred from the configured serializer metadata.</exception>
    public AsyncApiDocument Build()
    {
        var document = new DocumentBuilder(_serializerOptions);
        _configure(document);
        var info = document.BuildInfo();

        foreach (var message in _messages)
        {
            message(document);
        }

        var channels = new Dictionary<string, AsyncApiChannel>(StringComparer.Ordinal);

        foreach (var factory in _channels)
        {
            var definition = CreateDefinition(factory);
            var channel = new ChannelBuilder(_serializerOptions);
            definition.Configure(channel);
            var id = DocumentJson.RequireName(channel.Id, "channel ID");
            var value = channel.Build(id, document);
            DocumentJson.Add(channels, id, value, "channel ID");
        }

        var operations = new Dictionary<string, AsyncApiOperation>(StringComparer.Ordinal);

        foreach (var factory in _operations)
        {
            var definition = CreateDefinition(factory);
            var operation = new OperationBuilder(_serializerOptions);
            definition.Configure(operation);
            var id = DocumentJson.RequireName(operation.Id, "operation ID");
            var value = operation.Build(id, channels, document);
            DocumentJson.Add(operations, id, value, "operation ID");
        }

        return document.Build(info, channels, operations);
    }

    private static T CreateDefinition<T>(Func<T> factory) where T : class
    {
        return factory() ?? throw new InvalidOperationException($"An AsyncAPI factory for '{typeof(T)}' returned null.");
    }
}
