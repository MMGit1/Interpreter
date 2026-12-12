using VirtualMachine.Contexts;

namespace VirtualMachine.Parsers.Links;

internal static class LocationParser
{
    public static VariableLocation? Parse(IEnumerator<string> current)
    {
        if (!current.MoveNext())
        {
            return null;
        }

        string kind = current.Current;

        if (!current.MoveNext())
        {
            return new VariableLocation.Legacy(kind);
        }

        string argument = current.Current;

        if (current.MoveNext())
        {
            return null;
        }

        if (kind == "Glob")
        {
            return new VariableLocation.Glob(argument);
        }

        if (!int.TryParse(argument, out int index) || index < 0)
        {
            return null;
        }

        return kind switch
        {
            "Loc" => new VariableLocation.Loc(index),
            "Arg" => new VariableLocation.Arg(index),
            _ => null
        };
    }
}
