using VirtualMachine.Commands;
using VirtualMachine.Parsers.Results;

namespace VirtualMachine.Parsers.Links;

public sealed class BeginParserLink : BaseCommandParserLink
{
    public override CommandParsingResult Parse(IEnumerator<string> current)
    {
        if (current.Current != "BEGIN")
        {
            return Next(current);
        }

        if (!current.MoveNext() || !int.TryParse(current.Current, out int argumentCount) || argumentCount < 0 ||
            !current.MoveNext() || !int.TryParse(current.Current, out int localCount) || localCount < 0 || current.MoveNext())
        {
            return new CommandParsingResult.Failure("BEGIN requires argument and local counts");
        }

        return new CommandParsingResult.Success(new Begin(argumentCount, localCount));
    }
}
