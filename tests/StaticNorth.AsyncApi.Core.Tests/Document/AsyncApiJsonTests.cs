using System.Collections.Immutable;
using System.Text;
using System.Text.Json;

namespace StaticNorth.AsyncApi.Core.Tests;

public sealed class AsyncApiJsonTests
{
    [Test]
    public async Task ReadsTheOrdersContract()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "orders.asyncapi.json");
        var fixture = await File.ReadAllBytesAsync(fixturePath);
        var document = AsyncApiJson.Read(fixture);
        var channel = document.Channels!["orders"];
        var operation = document.Operations!["publishOrderCreated"];
        var message = document.Components!.Messages!["OrderCreated"];

        await Assert
            .That(document.SpecificationVersion)
            .IsEqualTo("3.1.0");
        await Assert
            .That(document.Info.Title)
            .IsEqualTo("Orders");
        await Assert
            .That(document.Info.Version)
            .IsEqualTo("1.0.0");
        await Assert
            .That(channel.Address)
            .StartsWith("orders.");
        await Assert
            .That(operation.Action)
            .IsEqualTo(AsyncApiOperationAction.Send);
        await Assert
            .That(message.Name)
            .IsEqualTo("order.created");
    }

    [Test]
    public async Task WritesObjectsInOrdinalOrderAndPreservesArrayOrderAndNumbers()
    {
        var original = AsyncApiJson.Read("""
            {
              "x-data": { "z": ["second", "first", 1.00], "A": true },
              "info": { "version": "1", "title": "T" },
              "asyncapi": "3.1.0"
            }
            """u8.ToArray());
        var expected = """
            {"asyncapi":"3.1.0","info":{"title":"T","version":"1"},"x-data":{"A":true,"z":["second","first",1.00]}}
            """;
        var written = AsyncApiJson.Write(original);
        var rewritten = AsyncApiJson.Write(AsyncApiJson.Read(written));

        await Assert
            .That(Encoding.UTF8.GetString(written))
            .IsEqualTo(expected);
        await Assert
            .That(Encoding.UTF8.GetString(rewritten))
            .IsEqualTo(expected);
    }

    [Test]
    public async Task PreservesOpaqueBindingsAndLocalReferences()
    {
        var input = """
            {
              "asyncapi": "3.1.0",
              "info": { "title": "T", "version": "1", "x-info": true },
              "channels": {
                "orders": {
                  "address": null,
                  "bindings": {
                    "example": { "bindingVersion": "0.1.0", "setting": 1 },
                    "x-note": { "arbitrary": true }
                  },
                  "messages": { "created": { "$ref": "#/components/messages/created" } },
                  "x-channel": ["first", "second"],
                  "futureField": {"test": 1e+2}
                },
                "other": {}
              },
              "operations": {
                "created": {
                  "action": "send",
                  "channel": { "$ref": "#/channels/orders" },
                  "messages": [],
                  "bindings": { "$ref": "#/components/operationBindings/documented" }
                },
                "external": { "$ref": "./operations.json#/receive" }
              },
              "components": {
                "messages": {
                  "created": {
                    "name": "created",
                    "deprecated": false,
                    "headers": { "schemaFormat": "application/schema+json;version=draft-07", "schema": { "type": "object" }, "x-author": "team" },
                    "payload": { "$ref": "#/components/schemas/amount", "default": 2.00 },
                    "examples": [{ "payload": null }]
                  }
                },
                "operationBindings": { "documented": { "amqp": { "ack": false } } },
                "schemas": {
                  "amount": { "type": "number", "minimum": 1.00 },
                  "unformatted": { "schema": true },
                  "proto": { "schemaFormat": "application/vnd.google.protobuf;version=2", "schema": "message Sample {}" }
                }
              }
            }
            """u8.ToArray();
        var document = AsyncApiJson.Read(input);
        var channel = document.Channels!["orders"];
        var operation = document.Operations!["created"];
        var components = document.Components!;
        var message = components.Messages!["created"];
        var binding = channel.Bindings!.Protocols["example"];

        await Assert
            .That(channel.Messages!["created"].Reference)
            .IsEqualTo("#/components/messages/created");
        await Assert
            .That(operation.Channel?.Target)
            .IsEqualTo("#/channels/orders");
        await Assert
            .That(document.Operations["external"].Reference)
            .IsEqualTo("./operations.json#/receive");
        await Assert
            .That(operation.Messages.IsEmpty)
            .IsTrue();
        await Assert
            .That(channel.HasAddress && channel.Address is null)
            .IsTrue();
        await Assert
            .That(document.Channels["other"].HasAddress)
            .IsFalse();
        await Assert
            .That(binding.BindingVersion)
            .IsEqualTo("0.1.0");
        await Assert
            .That(binding.AdditionalFields["setting"].GetInt32())
            .IsEqualTo(1);
        await Assert
            .That(operation.Bindings?.Reference)
            .IsEqualTo("#/components/operationBindings/documented");
        await Assert
            .That(components.OperationBindings!["documented"].Protocols.ContainsKey("amqp"))
            .IsTrue();
        await Assert
            .That(message.Payload?.Reference)
            .IsEqualTo("#/components/schemas/amount");
        await Assert
            .That(message.Headers?.Format)
            .IsEqualTo("application/schema+json;version=draft-07");
        await Assert
            .That(components.Schemas!["unformatted"].IsMultiFormat)
            .IsTrue();
        await Assert
            .That(components.Schemas!["proto"].Definition.GetString())
            .IsEqualTo("message Sample {}");
        await Assert
            .That(document.Info.AdditionalFields["x-info"].GetBoolean())
            .IsTrue();
        await Assert
            .That(channel.AdditionalFields["futureField"].GetProperty("test").GetRawText())
            .IsEqualTo("1e+2");
        await Assert
            .That(message.Deprecated == false)
            .IsTrue();
        await Assert
            .That(message.Examples[0].Payload is null && message.Examples[0].HasPayload)
            .IsTrue();

        using var original = JsonDocument.Parse(input);
        using var written = JsonDocument.Parse(AsyncApiJson.Write(document));
        var root = written.RootElement;
        var schema = root.GetProperty("components").GetProperty("messages").GetProperty("created").GetProperty("payload");

        await Assert
            .That(JsonElement.DeepEquals(original.RootElement, root))
            .IsTrue();
        await Assert
            .That(schema.GetProperty("default").GetRawText())
            .IsEqualTo("2.00");
    }

    [Test]
    public async Task ExampleValuesUseClrTypesAndPreserveTheirWireRepresentation()
    {
        var input = """
            {"asyncapi":"3.1.0","components":{"messages":{"sample":{"examples":[
              {"headers":{"Attempt":3,"Enabled":true,"trace":null},"payload":{"amount":2.00,"nested":[1e+2,"value",null]}},
              {"payload":null},
              {"headers":{}},
              {"payload":18446744073709551616}
            ]}}},"info":{"title":"T","version":"1"}}
            """u8.ToArray();
        var document = AsyncApiJson.Read(input);
        var examples = document.Components!.Messages!["sample"].Examples;
        var headers = examples[0].Headers!;
        var payload = (IReadOnlyDictionary<string, object?>)examples[0].Payload!;
        var nested = (ImmutableArray<object?>)payload["nested"]!;

        await Assert
            .That(headers["Attempt"] is 3L && headers["Enabled"] is true && headers["trace"] is null)
            .IsTrue();
        await Assert
            .That(payload["amount"] is 2.00m && nested[0] is 100m && nested[1] is "value" && nested[2] is null)
            .IsTrue();
        await Assert
            .That(examples[1].HasPayload && examples[1].Payload is null && !examples[2].HasPayload)
            .IsTrue();
        await Assert
            .That(examples[2].Headers?.Count)
            .IsEqualTo(0);

        var output = AsyncApiJson.Write(document);
        using var written = JsonDocument.Parse(output);
        var writtenExamples = written.RootElement
            .GetProperty("components")
            .GetProperty("messages")
            .GetProperty("sample")
            .GetProperty("examples");
        var writtenPayload = writtenExamples[0].GetProperty("payload");

        await Assert
            .That(writtenPayload.GetProperty("amount").GetRawText())
            .IsEqualTo("2.00");
        await Assert
            .That(writtenPayload.GetProperty("nested")[0].GetRawText())
            .IsEqualTo("1e+2");
        await Assert
            .That(writtenExamples[3].GetProperty("payload").GetRawText())
            .IsEqualTo("18446744073709551616");
        using var original = JsonDocument.Parse(input);

        await Assert
            .That(JsonElement.DeepEquals(original.RootElement, written.RootElement))
            .IsTrue();
    }

    [Test]
    public async Task SnapshotsRegularCSharpExampleValues()
    {
        var values = new List<int> { 1, 2 };
        var headers = new Dictionary<string, object?> { ["Attempt"] = 3 };
        var example = new AsyncApiMessageExample
        {
            Payload = new { Values = values },
            Headers = headers
        };
        values.Add(4);
        headers["Attempt"] = 5;

        var message = new AsyncApiMessage { Examples = [example] };
        var document = new AsyncApiDocument
        {
            Info = new AsyncApiInfo("T", "1"),
            Components = new AsyncApiComponents
            {
                Messages = ImmutableDictionary<string, AsyncApiMessage>.Empty.Add("sample", message)
            }
        };
        var roundTrip = AsyncApiJson.Read(AsyncApiJson.Write(document));
        var reloaded = roundTrip.Components!.Messages!["sample"].Examples[0];
        var payload = (IReadOnlyDictionary<string, object?>)reloaded.Payload!;
        var items = (ImmutableArray<object?>)payload["Values"]!;

        await Assert
            .That(reloaded.Headers!["Attempt"] is 3L)
            .IsTrue();
        await Assert
            .That(items.Length == 2 && items[0] is 1L && items[1] is 2L)
            .IsTrue();
    }

    [Test]
    [Arguments("{}")]
    [Arguments("[]")]
    [Arguments("{\"asyncapi\":\"3.0.0\",\"info\":{\"title\":\"T\",\"version\":\"1\"}}")]
    [Arguments("{\"asyncapi\":\"3.1.0\",\"info\":{\"title\":\"T\"}}")]
    [Arguments("{\"asyncapi\":\"3.1.0\",\"info\":{\"title\":1,\"version\":\"1\"}}")]
    [Arguments("{\"asyncapi\":\"3.1.0\",\"info\":{\"title\":\"T\",\"version\":\"1\"},\"channels\":[]}")]
    [Arguments("{\"asyncapi\":\"3.1.0\",\"info\":{\"title\":\"T\",\"version\":\"1\",\"title\":\"Duplicate\"}}")]
    [Arguments("""{"asyncapi":"3.1.0","info":{"title":"T","version":"1"},"operations":null}""")]
    [Arguments("""{"asyncapi":"3.1.0","info":{"title":"T","version":"1"},"operations":{"bad":{"action":"Send"}}}""")]
    [Arguments("""{"asyncapi":"3.1.0","info":{"title":"T","version":"1"},"operations":{"bad":{"action":0}}}""")]
    [Arguments("{\"asyncapi\":")]
    public async Task RejectsInvalidDocumentRootsAndMalformedJson(string json)
    {
        var input = Encoding.UTF8.GetBytes(json);

        await Assert
            .That(() => AsyncApiJson.Read(input))
            .Throws<JsonException>();
    }
}
