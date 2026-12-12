using System.Text.Json;

namespace Compiler.CodeGeneration;

internal sealed record LocationInstruction(string Opcode, VariableLocation Location) : IVmInstruction
{
    public void WriteTo(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WritePropertyName(Opcode);
        writer.WriteStartArray();

        switch (Location)
        {
            case VariableLocation.Glob global:
                writer.WriteStringValue("Glob");
                writer.WriteStringValue(global.Name);
                break;
            case VariableLocation.Loc local:
                writer.WriteStringValue("Loc");
                writer.WriteNumberValue(local.Index);
                break;
            case VariableLocation.Arg argument:
                writer.WriteStringValue("Arg");
                writer.WriteNumberValue(argument.Index);
                break;
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }
}
