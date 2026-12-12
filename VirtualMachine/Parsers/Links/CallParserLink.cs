using VirtualMachine.Commands;
using VirtualMachine.Parsers.Results;

namespace VirtualMachine.Parsers.Links;

public sealed class CallParserLink : BaseCommandParserLink
{
    public override CommandParsingResult Parse(IEnumerator<string> current)
    {
        if (current.Current != "CALL")
        {
            return Next(current);
        }

        if (!current.MoveNext())
        {
            return new CommandParsingResult.Failure("CALL requires a label");
        }

        string name = current.Current;

        return !current.MoveNext()
            ? new CommandParsingResult.Success(new Call(name))
            : new CommandParsingResult.Failure("CALL requires a label");
    }
}
