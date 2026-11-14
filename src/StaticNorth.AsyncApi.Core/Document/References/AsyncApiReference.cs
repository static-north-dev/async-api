using System.Text.Json.Serialization;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Points to a definition elsewhere in this document or in another document.</summary>
/// <param name="Target">The URI reference, including any fragment.</param>
public sealed record AsyncApiReference([property: JsonPropertyName("$ref")] string Target) : AsyncApiObject;
