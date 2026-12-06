using VirtualMachine.Commands;
using VirtualMachine.Parsers.Results;

namespace VirtualMachine.Parsers.Links;

public sealed class PatternParserLink : BaseCommandParserLink
{
    public override CommandParsingResult Parse(IEnumerator<string> current)
    {
        if (current.Current != "PATT")
        {
            return Next(current);
        }

        if (!current.MoveNext())
        {
            return new CommandParsingResult.Failure("PATT requires a pattern");
        }

        string type = current.Current;

        if (type is "#int" or "#string" or "#array" or "#sexp")
        {
            return current.MoveNext()
                ? new CommandParsingResult.Failure("Unexpected pattern argument")
                : new CommandParsingResult.Success(new Pattern(type));
        }

        if (type != "Tag" || !current.MoveNext())
        {
            return new CommandParsingResult.Failure("Unknown pattern");
        }

        string name = current.Current;

        if (!current.MoveNext() || !int.TryParse(current.Current, out int argumentCount) ||
            argumentCount < 0 || current.MoveNext())
        {
            return new CommandParsingResult.Failure("Tag requires a name and argument count");
        }

        return new CommandParsingResult.Success(new Pattern(type, name, argumentCount));
    }
}
