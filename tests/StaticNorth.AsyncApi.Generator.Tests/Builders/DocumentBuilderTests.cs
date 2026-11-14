using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator.Tests;

public sealed class DocumentBuilderTests
{
    [Test]
    public async Task BuildsFreshSnapshotsAndValidatesChannelMembership()
    {
        var builds = 0;
        var builder = new AsyncApiDocumentBuilder(document =>
        {
            builds++;
            document.Info("Tests", "1.0.0");
        });
        builder
            .AddChannel(static () => new TestChannelDefinition())
            .AddOperation(static () => new TestOperationDefinition());

        await Assert
            .That(builds)
            .IsEqualTo(0);
        await Assert
            .That(() => builder.Build())
            .Throws<InvalidOperationException>();
        await Assert
            .That(builds)
            .IsEqualTo(1);
    }

    [Test]
    [Arguments(AsyncApiOperationAction.Send)]
    [Arguments(AsyncApiOperationAction.Receive)]
    public async Task WritesOperationActionAndEscapesReferences(AsyncApiOperationAction action)
    {
        var schema = new JsonObject { ["type"] = "string" };
        var builder = new AsyncApiDocumentBuilder(document => document.Info("Tests", "1.0.0"));
        builder
            .AddMessage(() => new TextMessageDefinition(schema, "first"))
            .AddMessage(() => new TextMessageDefinition(schema, "second"))
            .AddChannel(() => new TestChannelDefinition("channel/~%#", "first", "message/~%#"))
            .AddOperation(() => new TestOperationDefinition("channel/~%#", "message/~%#", action));
        var document = builder.Build();
        var channel = document.Channels!["channel/~%#"];
        var operation = document.Operations!["processText"];
        var channelMessage = channel.Messages!["message/~%#"];

        await Assert
            .That(operation.Action)
            .IsEqualTo(action);
        await Assert
            .That(operation.Channel?.Target)
            .IsEqualTo("#/channels/channel~1~0%25%23");
        await Assert
            .That(operation.Messages[0].Target)
            .IsEqualTo("#/channels/channel~1~0%25%23/messages/message~1~0%25%23");
        await Assert
            .That(channelMessage.Reference)
            .IsEqualTo("#/components/messages/first");
    }

    [Test]
    public async Task CallsTheFactoryAgainAfterFailure()
    {
        var id = "first";
        var schema = new JsonObject { ["type"] = "string" };
        var builder = new AsyncApiDocumentBuilder(document => document.Info("Tests", "1.0.0"));
        builder
            .AddMessage(() => new TextMessageDefinition(schema, "first"))
            .AddMessage(() => new TextMessageDefinition(schema, id));

        await Assert
            .That(() => builder.Build())
            .Throws<InvalidOperationException>();

        id = "second";
        var document = builder.Build();
        var messages = document.Components!.Messages!;

        await Assert
            .That(messages.ContainsKey("first"))
            .IsTrue();
        await Assert
            .That(messages.ContainsKey("second"))
            .IsTrue();
    }

    [Test]
    public async Task RequiresAnExplicitSchemaForAnOpaquePayload()
    {
        var builder = new AsyncApiDocumentBuilder(document => document.Info("Tests", "1.0.0"));
        builder.AddMessage<object>(() => new OpaqueMessageDefinition());

        await Assert
            .That(() => builder.Build())
            .Throws<NotSupportedException>();
    }

    [Test]
    [Arguments("test.{region}")]
    [Arguments("test.{}")]
    [Arguments("test.{broken")]
    public async Task RejectsInvalidChannelAddressParameters(string address)
    {
        var builder = new AsyncApiDocumentBuilder(document => document.Info("Tests", "1.0.0"));
        builder.AddChannel(() => new TestChannelDefinition(address: address));

        await Assert
            .That(() => builder.Build())
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task SerializesBuilderValuesWithTheConfiguredOptionsAndSnapshotsThem()
    {
        var values = new List<int> { 1, 2 };
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
        var builder = new AsyncApiDocumentBuilder(document =>
        {
            document
                .Info("Tests", "1.0.0")
                .Schema("Any", true)
                .SecurityScheme("token", new AsyncApiSecurityScheme { Type = "http", Scheme = "bearer" })
                .OperationTrait("documented", new AsyncApiOperationTrait { Summary = "Example summary" })
                .WithExtension("x-values", values)
                .WithExtension("x-null", null)
                .Server("broker", server =>
                {
                    server
                        .Host("broker.example.com")
                        .Protocol("test")
                        .Bindings(new { test = new { CustomValue = 42 } });
                })
                .Server("typedBroker", server =>
                {
                    server
                        .Host("typed.example.com")
                        .Protocol("nats")
                        .Bindings(new AsyncApiBindings
                        {
                            Protocols = ImmutableDictionary<string, AsyncApiProtocolBinding>.Empty.Add(
                                "nats", new AsyncApiProtocolBinding { BindingVersion = "0.1.0" })
                        });
                });
            values.Add(3);
        }, options);
        var contract = builder.Build();
        var server = contract.Servers!["broker"];
        var binding = server.Bindings!.Protocols["test"];
        var components = contract.Components!;
        var schema = components.Schemas!["Any"];
        var security = components.SecuritySchemes!["token"];
        var trait = components.OperationTraits!["documented"];

        await Assert
            .That(binding.AdditionalFields["custom_value"].GetInt32())
            .IsEqualTo(42);
        await Assert
            .That(contract.Servers!["typedBroker"].Bindings!.Protocols["nats"].BindingVersion)
            .IsEqualTo("0.1.0");
        await Assert
            .That(schema.Definition.GetBoolean())
            .IsTrue();
        await Assert
            .That(security.Scheme)
            .IsEqualTo("bearer");
        await Assert
            .That(trait.Summary)
            .IsEqualTo("Example summary");
        await Assert
            .That(contract.AdditionalFields["x-values"].GetArrayLength())
            .IsEqualTo(2);
        await Assert
            .That(contract.AdditionalFields["x-null"].ValueKind)
            .IsEqualTo(JsonValueKind.Null);
    }

    [Test]
    public async Task SnapshotsExplicitSchemasAndKeepsDocumentOutputDeterministic()
    {
        var schema = new JsonObject { ["type"] = "string" };
        var builder = new AsyncApiDocumentBuilder(document => document.Info("Tests", "1.0.0"));
        builder.AddMessage<string>(() => new TextMessageDefinition(schema, "text"));
        var document = builder.Build();
        var initial = AsyncApiJson.Write(document);

        await Assert
            .That(initial.SequenceEqual(AsyncApiJson.Write(builder.Build())))
            .IsTrue();

        schema["type"] = "integer";

        await Assert
            .That(initial.SequenceEqual(AsyncApiJson.Write(document)))
            .IsTrue();
    }
}
