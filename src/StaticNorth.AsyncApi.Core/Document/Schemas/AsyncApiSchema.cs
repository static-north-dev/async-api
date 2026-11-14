using System.Text.Json;

namespace StaticNorth.AsyncApi.Core;

/// <summary>Describes an inline schema, a multi-format schema, or a reference to a schema.</summary>
public sealed record AsyncApiSchema : AsyncApiReferenceableObject
{
    /// <summary>Gets the schema format declared by a Multi Format Schema Object.</summary>
    public string? Format { get; init; }

    /// <summary>Gets a value indicating whether an explicit Multi Format Schema Object wraps the definition.</summary>
    public bool IsMultiFormat
    {
        get => field || Format is not null;
        init;
    }

    /// <summary>Gets the schema body in its declared format, when an inline body is present. The model holds a snapshot.</summary>
    public JsonElement Definition
    {
        get;
        init => field = value.ValueKind == JsonValueKind.Undefined ? default : value.Clone();
    }
}
