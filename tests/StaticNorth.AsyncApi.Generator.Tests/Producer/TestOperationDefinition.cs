using StaticNorth.AsyncApi.Core;

namespace StaticNorth.AsyncApi.Generator.Tests;

internal sealed class TestOperationDefinition(
    string channel = "test",
    string key = "missing",
    AsyncApiOperationAction action = AsyncApiOperationAction.Send) : IAsyncApiOperationDefinition
{
    public void Configure(IOperationBuilder operation)
    {
        operation
            .Name("processText")
            .Channel(channel)
            .Message(key);

        if (action == AsyncApiOperationAction.Send)
        {
            operation.Send();
        }
        else
        {
            operation.Receive();
        }
    }
}
