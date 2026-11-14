using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator;

internal sealed class OperationBuilder(JsonSerializerOptions serializerOptions) : IOperationBuilder
{
    private readonly List<string> _messages = [];
    private readonly List<string> _traits = [];
    private AsyncApiOperationAction? _action;
    private string? _description;
    private AsyncApiBindings? _bindings;
    private Dictionary<string, JsonElement>? _extensions;

    internal string? Id { get; private set; }
    private string? ChannelId { get; set; }

    public IOperationBuilder Name(string id)
    {
        Id = DocumentJson.RequireName(id, "operation ID");
        return this;
    }

    public IOperationBuilder Channel(string id)
    {
        var channelId = DocumentJson.RequireName(id, "operation channel ID");

        if (ChannelId is not null && !string.Equals(ChannelId, channelId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"An operation cannot reference both '{ChannelId}' and '{channelId}'.");
        }

        ChannelId = channelId;
        return this;
    }

    public IOperationBuilder Send()
    {
        return SetAction(AsyncApiOperationAction.Send);
    }

    public IOperationBuilder Receive()
    {
        return SetAction(AsyncApiOperationAction.Receive);
    }

    private OperationBuilder SetAction(AsyncApiOperationAction value)
    {
        if (_action is { } previous && previous != value)
        {
            throw new InvalidOperationException("An AsyncAPI operation can declare only one action.");
        }

        _action = value;
        return this;
    }

    public IOperationBuilder Description(string description)
    {
        _description = description;
        return this;
    }

    public IOperationBuilder Message(string channelMessageKey)
    {
        var key = DocumentJson.RequireName(channelMessageKey, "operation message key");

        if (_messages.Contains(key, StringComparer.Ordinal))
        {
            throw new InvalidOperationException($"Duplicate AsyncAPI operation message key '{key}'.");
        }

        _messages.Add(key);
        return this;
    }

    public IOperationBuilder Trait(string id)
    {
        var trait = DocumentJson.ComponentId(id, "operation trait ID");

        if (_traits.Contains(trait, StringComparer.Ordinal))
        {
            throw new InvalidOperationException($"Duplicate AsyncAPI operation trait '{trait}'.");
        }

        _traits.Add(trait);
        return this;
    }

    public IOperationBuilder Bindings(JsonObject bindings)
    {
        return Bindings<JsonObject>(bindings);
    }

    public IOperationBuilder Bindings<TBindings>(TBindings bindings)
    {
        _bindings = DocumentJson.Definition<AsyncApiBindings, TBindings>(bindings, serializerOptions, nameof(bindings));
        return this;
    }

    public IOperationBuilder WithExtension(string name, JsonNode? value)
    {
        return WithExtension<JsonNode?>(name, value);
    }

    public IOperationBuilder WithExtension<TValue>(string name, TValue value)
    {
        DocumentJson.SetExtension(ref _extensions, name, value, serializerOptions);
        return this;
    }

    internal AsyncApiOperation Build(
        string id,
        Dictionary<string, AsyncApiChannel> channels,
        DocumentBuilder document)
    {
        var channelId = DocumentJson.RequireName(ChannelId, $"operation '{id}' channel ID");

        if (!channels.TryGetValue(channelId, out var channel))
        {
            throw new InvalidOperationException($"AsyncAPI operation '{id}' references unknown channel '{channelId}'.");
        }

        var action = _action ?? throw new InvalidOperationException($"AsyncAPI operation '{id}' action is required.");
        var pointer = $"#/channels/{DocumentJson.PointerToken(channelId)}";
        ImmutableArray<AsyncApiReference>.Builder? messages = null;

        if (_messages.Count != 0)
        {
            messages = ImmutableArray.CreateBuilder<AsyncApiReference>(_messages.Count);

            foreach (var key in _messages)
            {
                if (channel.Messages?.ContainsKey(key) != true)
                {
                    throw new InvalidOperationException(
                        $"AsyncAPI operation '{id}' references message key '{key}', which is absent from channel '{channelId}'.");
                }

                var reference = $"{pointer}/messages/{DocumentJson.PointerToken(key)}";
                messages.Add(new AsyncApiReference(reference));
            }
        }

        ImmutableArray<AsyncApiOperationTrait>.Builder? traits = null;

        if (_traits.Count != 0)
        {
            traits = ImmutableArray.CreateBuilder<AsyncApiOperationTrait>(_traits.Count);

            foreach (var traitId in _traits)
            {
                if (!document.OperationTraits.ContainsKey(traitId))
                {
                    throw new InvalidOperationException($"AsyncAPI operation '{id}' references unknown trait '{traitId}'.");
                }

                var reference = $"#/components/operationTraits/{DocumentJson.PointerToken(traitId)}";
                traits.Add(new AsyncApiOperationTrait { Reference = reference });
            }
        }

        return new AsyncApiOperation
        {
            Action = action,
            Channel = new AsyncApiReference(pointer),
            Description = _description,
            Messages = messages is null ? default : messages.MoveToImmutable(),
            Traits = traits is null ? default : traits.MoveToImmutable(),
            Bindings = _bindings,
            ExtensionData = DocumentJson.CopyExtensions(_extensions)
        };
    }
}
