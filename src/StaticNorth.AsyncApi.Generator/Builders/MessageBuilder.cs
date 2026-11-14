using System.Text.Json;
using System.Text.Json.Nodes;
using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator;

internal sealed class MessageBuilder<TMessage>(JsonSerializerOptions serializerOptions) : IMessageBuilder<TMessage>
{
    private readonly Dictionary<string, Type> _headers = new(StringComparer.Ordinal);
    private readonly List<string> _requiredHeaders = [];
    private string? _id;
    private string? _name;
    private string? _contentType;
    private string? _description;
    private AsyncApiSchema? _payloadSchema;
    private AsyncApiSchema? _headersSchema;
    private AsyncApiBindings? _bindings;
    private AsyncApiCorrelationId? _correlationId;
    private List<AsyncApiMessageExample>? _examples;
    private Dictionary<string, JsonElement>? _extensions;

    public IMessageBuilder<TMessage> Id(string id)
    {
        _id = DocumentJson.ComponentId(id, "message ID");
        return this;
    }

    public IMessageBuilder<TMessage> Name(string name)
    {
        _name = DocumentJson.RequireName(name, "message name");
        return this;
    }

    public IMessageBuilder<TMessage> ContentType(string contentType)
    {
        _contentType = DocumentJson.RequireName(contentType, "message content type");
        return this;
    }

    public IMessageBuilder<TMessage> Description(string description)
    {
        _description = description;
        return this;
    }

    public IMessageBuilder<TMessage> Header<THeader>(string name, bool required = false)
    {
        var key = DocumentJson.RequireName(name, "header name");

        if (_headersSchema is not null || !_headers.TryAdd(key, typeof(THeader)))
        {
            throw new InvalidOperationException($"AsyncAPI header '{key}' conflicts with an existing header declaration.");
        }

        if (required)
        {
            _requiredHeaders.Add(key);
        }

        return this;
    }

    public IMessageBuilder<TMessage> Headers(JsonObject schema)
    {
        return Headers<JsonObject>(schema);
    }

    public IMessageBuilder<TMessage> Headers<TSchema>(TSchema schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        if (_headers.Count != 0)
        {
            throw new InvalidOperationException("An explicit AsyncAPI headers schema cannot be combined with typed headers.");
        }

        if (schema is AsyncApiSchema definition)
        {
            _headersSchema = definition;
        }
        else
        {
            var value = DocumentJson.SnapshotObject(schema, serializerOptions, nameof(schema));
            _headersSchema = AsyncApiJson.ReadSchema(value);
        }

        return this;
    }

    public IMessageBuilder<TMessage> CorrelationId(string location, string? description = null)
    {
        var expression = DocumentJson.RequireName(location, "correlation ID location");

        if (!expression.StartsWith("$message.header#/", StringComparison.Ordinal) &&
            !expression.StartsWith("$message.payload#/", StringComparison.Ordinal))
        {
            throw new ArgumentException("Use an AsyncAPI runtime expression pointing to a message header or payload field.", nameof(location));
        }

        _correlationId = new AsyncApiCorrelationId { Location = expression, Description = description };
        return this;
    }

    public IMessageBuilder<TMessage> Example(TMessage payload, JsonObject? headers = null)
    {
        return Example<JsonObject?>(payload, headers);
    }

    public IMessageBuilder<TMessage> Example<THeaders>(TMessage payload, THeaders headers)
    {
        var headerValues = headers is null
            ? default
            : DocumentJson.SnapshotObject(headers, serializerOptions, nameof(headers));

        _examples ??= [];
        _examples.Add(new AsyncApiMessageExample
        {
            PayloadJson = JsonSerializer.SerializeToElement(payload, serializerOptions),
            HeadersJson = headerValues
        });
        return this;
    }

    public IMessageBuilder<TMessage> PayloadSchema(JsonNode schema)
    {
        return PayloadSchema<JsonNode>(schema);
    }

    public IMessageBuilder<TMessage> PayloadSchema<TSchema>(TSchema schema)
    {
        _payloadSchema = DocumentJson.Schema(schema, serializerOptions);
        return this;
    }

    public IMessageBuilder<TMessage> Bindings(JsonObject bindings)
    {
        return Bindings<JsonObject>(bindings);
    }

    public IMessageBuilder<TMessage> Bindings<TBindings>(TBindings bindings)
    {
        _bindings = DocumentJson.Definition<AsyncApiBindings, TBindings>(bindings, serializerOptions, nameof(bindings));
        return this;
    }

    public IMessageBuilder<TMessage> WithExtension(string name, JsonNode? value)
    {
        return WithExtension<JsonNode?>(name, value);
    }

    public IMessageBuilder<TMessage> WithExtension<TValue>(string name, TValue value)
    {
        DocumentJson.SetExtension(ref _extensions, name, value, serializerOptions);
        return this;
    }

    internal void AddTo(DocumentBuilder document)
    {
        var id = DocumentJson.ComponentId(_id ?? _name, "message ID or name");

        if (document.Messages.ContainsKey(id))
        {
            throw new InvalidOperationException($"Duplicate AsyncAPI message ID '{id}'.");
        }

        var payload = _payloadSchema;

        if (payload is null)
        {
            var pointer = $"#/components/schemas/{DocumentJson.PointerToken(id)}";
            var schema = PayloadSchemaExporter.Export(serializerOptions, typeof(TMessage), pointer);
            var value = AsyncApiJson.ReadSchema(JsonSerializer.SerializeToElement(schema));
            DocumentJson.Add(document.Schemas, id, value, "schema component ID");
            payload = new AsyncApiSchema { Reference = pointer };
        }

        document.Messages.Add(id, new AsyncApiMessage
        {
            Name = _name,
            ContentType = _contentType,
            Description = _description,
            Payload = payload,
            Headers = BuildHeaders(id),
            CorrelationId = _correlationId,
            Examples = _examples is null ? default : [.. _examples],
            Bindings = _bindings,
            ExtensionData = DocumentJson.CopyExtensions(_extensions)
        });
    }

    private AsyncApiSchema? BuildHeaders(string id)
    {
        if (_headersSchema is not null)
        {
            return _headersSchema;
        }

        if (_headers.Count == 0)
        {
            return null;
        }

        var properties = new JsonObject();
        var headers = new JsonObject { ["type"] = "object", ["properties"] = properties };

        foreach (var (name, type) in _headers)
        {
            var pointer = $"#/components/messages/{DocumentJson.PointerToken(id)}/headers/properties/{DocumentJson.PointerToken(name)}";
            properties.Add(name, PayloadSchemaExporter.Export(serializerOptions, type, pointer));
        }

        if (_requiredHeaders.Count != 0)
        {
            headers["required"] = JsonSerializer.SerializeToNode(_requiredHeaders);
        }

        return new AsyncApiSchema { Definition = JsonSerializer.SerializeToElement(headers) };
    }
}
