using System.Text.Json;

namespace Compiler.CodeGeneration;

public sealed record BeginInstruction(int ArgumentCount, int LocalCount) : IVmInstruction
{
    public void WriteTo(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("BEGIN");
        writer.WriteStartArray();
        writer.WriteNumberValue(ArgumentCount);
        writer.WriteNumberValue(LocalCount);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }
}
