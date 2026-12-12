using VirtualMachine.Commands;
using VirtualMachine.Parsers.Results;

namespace VirtualMachine.Parsers.Links;

public sealed class EndParserLink : BaseCommandParserLink
{
    public override CommandParsingResult Parse(IEnumerator<string> current)
    {
        if (current.Current != "END")
        {
            return Next(current);
        }

        return !current.MoveNext()
            ? new CommandParsingResult.Success(new End())
            : new CommandParsingResult.Failure("END requires no arguments");
    }
}
