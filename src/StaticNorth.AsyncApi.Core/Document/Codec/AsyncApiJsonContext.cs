using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(AsyncApiDocument))]
[JsonSerializable(typeof(AsyncApiProtocolBinding))]
internal sealed partial class AsyncApiJsonContext : JsonSerializerContext;
