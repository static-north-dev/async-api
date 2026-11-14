using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator;

internal sealed class ChannelBuilder(JsonSerializerOptions serializerOptions) : IChannelBuilder
{
    internal string? Id { get; private set; }
    private readonly Dictionary<string, AsyncApiParameter> _parameters = new(StringComparer.Ordinal);
    private Dictionary<string, JsonElement>? _extensions;
    private string? _address;
    private bool _hasAddress;
    private string? _description;
    private AsyncApiBindings? _bindings;
    internal Dictionary<string, string> Messages { get; } = new(StringComparer.Ordinal);
    internal List<string> Servers { get; } = [];

    public IChannelBuilder Name(string id)
    {
        var channelId = DocumentJson.RequireName(id, "channel ID");

        if (Id is not null && !string.Equals(Id, channelId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Channel '{Id}' cannot also use channel ID '{channelId}'.");
        }

        Id = channelId;
        return this;
    }

    public IChannelBuilder Address(string? address)
    {
        _address = address;
        _hasAddress = true;
        return this;
    }

    public IChannelBuilder Description(string description)
    {
        _description = description;
        return this;
    }

    public IChannelBuilder Message(string messageId, string? key = null)
    {
        var id = DocumentJson.ComponentId(messageId, "message ID");
        var channelKey = DocumentJson.RequireName(key ?? id, "channel message key");

        if (!Messages.TryAdd(channelKey, id))
        {
            throw new InvalidOperationException($"Duplicate AsyncAPI channel message key '{channelKey}'.");
        }

        return this;
    }

    public IChannelBuilder Server(string id)
    {
        var server = DocumentJson.RequireName(id, "server ID");

        if (Servers.Contains(server, StringComparer.Ordinal))
        {
            throw new InvalidOperationException($"Duplicate AsyncAPI channel server '{server}'.");
        }

        Servers.Add(server);
        return this;
    }

    public IChannelBuilder Parameter(string name, JsonObject parameter)
    {
        return Parameter<JsonObject>(name, parameter);
    }

    public IChannelBuilder Parameter<TParameter>(string name, TParameter parameter)
    {
        var value = DocumentJson.Definition<AsyncApiParameter, TParameter>(parameter, serializerOptions, nameof(parameter));
        var key = DocumentJson.RequireName(name, "channel parameter name");
        DocumentJson.Add(_parameters, key, value, "channel parameter");
        return this;
    }

    public IChannelBuilder Bindings(JsonObject bindings)
    {
        return Bindings<JsonObject>(bindings);
    }

    public IChannelBuilder Bindings<TBindings>(TBindings bindings)
    {
        _bindings = DocumentJson.Definition<AsyncApiBindings, TBindings>(bindings, serializerOptions, nameof(bindings));
        return this;
    }

    public IChannelBuilder WithExtension(string name, JsonNode? value)
    {
        return WithExtension<JsonNode?>(name, value);
    }

    public IChannelBuilder WithExtension<TValue>(string name, TValue value)
    {
        DocumentJson.SetExtension(ref _extensions, name, value, serializerOptions);
        return this;
    }

    internal AsyncApiChannel Build(string id, DocumentBuilder document)
    {
        ValidateAddress(id);

        ImmutableDictionary<string, AsyncApiMessage>.Builder? messages = null;

        if (Messages.Count != 0)
        {
            messages = ImmutableDictionary.CreateBuilder<string, AsyncApiMessage>(StringComparer.Ordinal);

            foreach (var (key, messageId) in Messages)
            {
                if (!document.Messages.ContainsKey(messageId))
                {
                    throw new InvalidOperationException($"AsyncAPI channel '{id}' references unknown message '{messageId}'.");
                }

                var reference = $"#/components/messages/{DocumentJson.PointerToken(messageId)}";
                messages.Add(key, new AsyncApiMessage { Reference = reference });
            }
        }

        ImmutableArray<AsyncApiReference>.Builder? servers = null;

        if (Servers.Count != 0)
        {
            servers = ImmutableArray.CreateBuilder<AsyncApiReference>(Servers.Count);

            foreach (var serverId in Servers)
            {
                if (!document.Servers.ContainsKey(serverId))
                {
                    throw new InvalidOperationException($"AsyncAPI channel '{id}' references unknown server '{serverId}'.");
                }

                var reference = $"#/servers/{DocumentJson.PointerToken(serverId)}";
                servers.Add(new AsyncApiReference(reference));
            }
        }

        return new AsyncApiChannel
        {
            Address = _address,
            HasAddress = _hasAddress,
            Description = _description,
            Parameters = _parameters.Count == 0 ? null : _parameters.ToImmutableDictionary(StringComparer.Ordinal),
            Messages = messages?.ToImmutable(),
            Servers = servers is null ? default : servers.MoveToImmutable(),
            Bindings = _bindings,
            ExtensionData = DocumentJson.CopyExtensions(_extensions)
        };
    }

    private void ValidateAddress(string id)
    {
        var remaining = _address.AsSpan();
        var brace = remaining.IndexOfAny('{', '}');

        if (brace < 0 && _parameters.Count == 0)
        {
            return;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);

        while (brace >= 0)
        {
            if (remaining[brace] != '{')
            {
                throw new InvalidOperationException($"AsyncAPI channel '{id}' has an invalid address expression.");
            }

            remaining = remaining[(brace + 1)..];
            var end = remaining.IndexOfAny('{', '}');

            if (end <= 0 || remaining[end] != '}')
            {
                throw new InvalidOperationException($"AsyncAPI channel '{id}' has an invalid address expression.");
            }

            names.Add(remaining[..end].ToString());
            remaining = remaining[(end + 1)..];
            brace = remaining.IndexOfAny('{', '}');
        }

        if (names.Count != _parameters.Count || _parameters.Keys.Any(name => !names.Contains(name)))
        {
            throw new InvalidOperationException($"AsyncAPI channel '{id}' must declare exactly the parameters used in its address.");
        }
    }
}
