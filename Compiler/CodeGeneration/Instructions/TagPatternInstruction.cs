using System.Text.Json;

namespace Compiler.CodeGeneration;

public sealed record TagPatternInstruction(string Name, int ArgumentCount) : IVmInstruction
{
    public void WriteTo(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("PATT");
        writer.WriteStartArray();
        writer.WriteStringValue("Tag");
        writer.WriteStringValue(Name);
        writer.WriteNumberValue(ArgumentCount);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }
}
