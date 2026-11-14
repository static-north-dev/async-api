using System.Text.Json;
using System.Text.Json.Nodes;
using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator;

internal sealed class ServerBuilder(JsonSerializerOptions serializerOptions) : IServerBuilder
{
    private string? _host;
    private string? _protocol;
    private string? _protocolVersion;
    private string? _description;
    private AsyncApiBindings? _bindings;
    private Dictionary<string, JsonElement>? _extensions;

    public IServerBuilder Host(string host)
    {
        _host = DocumentJson.RequireName(host, "server host");
        return this;
    }

    public IServerBuilder Protocol(string protocol, string? version = null)
    {
        _protocol = DocumentJson.RequireName(protocol, "server protocol");

        _protocolVersion = version;
        return this;
    }

    public IServerBuilder Description(string description)
    {
        _description = description;
        return this;
    }

    public IServerBuilder Bindings(JsonObject bindings)
    {
        return Bindings<JsonObject>(bindings);
    }

    public IServerBuilder Bindings<TBindings>(TBindings bindings)
    {
        _bindings = DocumentJson.Definition<AsyncApiBindings, TBindings>(bindings, serializerOptions, nameof(bindings));
        return this;
    }

    public IServerBuilder WithExtension(string name, JsonNode? value)
    {
        return WithExtension<JsonNode?>(name, value);
    }

    public IServerBuilder WithExtension<TValue>(string name, TValue value)
    {
        DocumentJson.SetExtension(ref _extensions, name, value, serializerOptions);
        return this;
    }

    internal AsyncApiServer Build(string id)
    {
        return new AsyncApiServer
        {
            Host = DocumentJson.RequireName(_host, $"server '{id}' host"),
            Protocol = DocumentJson.RequireName(_protocol, $"server '{id}' protocol"),
            ProtocolVersion = _protocolVersion,
            Description = _description,
            Bindings = _bindings,
            ExtensionData = DocumentJson.CopyExtensions(_extensions)
        };
    }
}
