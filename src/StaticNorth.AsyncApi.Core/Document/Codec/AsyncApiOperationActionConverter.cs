using System.Text.Json;
using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

internal sealed class AsyncApiOperationActionConverter : JsonConverter<AsyncApiOperationAction>
{
    public override AsyncApiOperationAction Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            if (reader.ValueTextEquals("send"u8))
            {
                return AsyncApiOperationAction.Send;
            }

            if (reader.ValueTextEquals("receive"u8))
            {
                return AsyncApiOperationAction.Receive;
            }
        }

        throw new JsonException("An AsyncAPI operation action must be 'send' or 'receive'.");
    }

    public override void Write(Utf8JsonWriter writer, AsyncApiOperationAction value, JsonSerializerOptions options)
    {
        var action = value switch
        {
            AsyncApiOperationAction.Send => "send"u8,
            AsyncApiOperationAction.Receive => "receive"u8,
            _ => throw new JsonException("An AsyncAPI operation action must be 'send' or 'receive'.")
        };

        writer.WriteStringValue(action);
    }
}
