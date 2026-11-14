using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator;

internal sealed class DocumentBuilder(JsonSerializerOptions serializerOptions) : IDocumentBuilder
{
    private readonly List<AsyncApiTag> _tags = [];
    private readonly Dictionary<string, AsyncApiSecurityScheme> _securitySchemes = new(StringComparer.Ordinal);
    private Dictionary<string, JsonElement>? _extensions;
    private string? _title;
    private string? _version;
    private string? _description;
    private string? _defaultContentType;

    internal Dictionary<string, AsyncApiServer> Servers { get; } = new(StringComparer.Ordinal);
    internal Dictionary<string, AsyncApiMessage> Messages { get; } = new(StringComparer.Ordinal);
    internal Dictionary<string, AsyncApiSchema> Schemas { get; } = new(StringComparer.Ordinal);
    internal Dictionary<string, AsyncApiOperationTrait> OperationTraits { get; } = new(StringComparer.Ordinal);

    public IDocumentBuilder Info(string title, string version)
    {
        _title = DocumentJson.RequireName(title, "info.title");
        _version = DocumentJson.RequireName(version, "info.version");
        return this;
    }

    public IDocumentBuilder Description(string description)
    {
        _description = description;
        return this;
    }

    public IDocumentBuilder DefaultContentType(string contentType)
    {
        _defaultContentType = DocumentJson.RequireName(contentType, "default content type");
        return this;
    }

    public IDocumentBuilder Server(string id, Action<IServerBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var serverId = DocumentJson.RequireName(id, "server ID");
        var server = new ServerBuilder(serializerOptions);
        configure(server);
        var value = server.Build(serverId);
        DocumentJson.Add(Servers, serverId, value, "server ID");
        return this;
    }

    public IDocumentBuilder Tag(string name, string? description = null)
    {
        var tagName = DocumentJson.RequireName(name, "tag name");

        if (_tags.Any(tag => tag.Name == tagName))
        {
            throw new InvalidOperationException($"Duplicate AsyncAPI tag '{tagName}'.");
        }

        _tags.Add(new AsyncApiTag { Name = tagName, Description = description });
        return this;
    }

    public IDocumentBuilder SecurityScheme(string id, JsonObject scheme)
    {
        return SecurityScheme<JsonObject>(id, scheme);
    }

    public IDocumentBuilder SecurityScheme<TScheme>(string id, TScheme scheme)
    {
        var value = DocumentJson.Definition<AsyncApiSecurityScheme, TScheme>(scheme, serializerOptions, nameof(scheme));
        var componentId = DocumentJson.ComponentId(id, "securitySchemes component ID");
        DocumentJson.Add(_securitySchemes, componentId, value, "securitySchemes component ID");
        return this;
    }

    public IDocumentBuilder Schema(string id, JsonNode schema)
    {
        return Schema<JsonNode>(id, schema);
    }

    public IDocumentBuilder Schema<TSchema>(string id, TSchema schema)
    {
        var value = DocumentJson.Schema(schema, serializerOptions);
        var componentId = DocumentJson.ComponentId(id, "schemas component ID");
        DocumentJson.Add(Schemas, componentId, value, "schemas component ID");
        return this;
    }

    public IDocumentBuilder OperationTrait(string id, JsonObject trait)
    {
        return OperationTrait<JsonObject>(id, trait);
    }

    public IDocumentBuilder OperationTrait<TTrait>(string id, TTrait trait)
    {
        var value = DocumentJson.Definition<AsyncApiOperationTrait, TTrait>(trait, serializerOptions, nameof(trait));
        var componentId = DocumentJson.ComponentId(id, "operationTraits component ID");
        DocumentJson.Add(OperationTraits, componentId, value, "operationTraits component ID");
        return this;
    }

    public IDocumentBuilder WithExtension(string name, JsonNode? value)
    {
        return WithExtension<JsonNode?>(name, value);
    }

    public IDocumentBuilder WithExtension<TValue>(string name, TValue value)
    {
        DocumentJson.SetExtension(ref _extensions, name, value, serializerOptions);
        return this;
    }

    internal AsyncApiInfo BuildInfo()
    {
        var title = DocumentJson.RequireName(_title, "info.title");
        var version = DocumentJson.RequireName(_version, "info.version");
        return new AsyncApiInfo(title, version)
        {
            Description = _description,
            Tags = _tags.Count == 0 ? default : [.. _tags]
        };
    }

    internal AsyncApiDocument Build(
        AsyncApiInfo info,
        Dictionary<string, AsyncApiChannel> channels,
        Dictionary<string, AsyncApiOperation> operations)
    {
        return new AsyncApiDocument
        {
            Info = info,
            DefaultContentType = _defaultContentType,
            Servers = AsSection(Servers),
            Channels = AsSection(channels),
            Operations = AsSection(operations),
            Components = BuildComponents(),
            ExtensionData = DocumentJson.CopyExtensions(_extensions)
        };
    }

    private AsyncApiComponents? BuildComponents()
    {
        if (Messages.Count == 0 && Schemas.Count == 0 && _securitySchemes.Count == 0 && OperationTraits.Count == 0)
        {
            return null;
        }

        return new AsyncApiComponents
        {
            Messages = AsSection(Messages),
            Schemas = AsSection(Schemas),
            SecuritySchemes = AsSection(_securitySchemes),
            OperationTraits = AsSection(OperationTraits)
        };
    }

    private static ImmutableDictionary<string, T>? AsSection<T>(Dictionary<string, T> values)
    {
        return values.Count == 0 ? null : values.ToImmutableDictionary(StringComparer.Ordinal);
    }
}
