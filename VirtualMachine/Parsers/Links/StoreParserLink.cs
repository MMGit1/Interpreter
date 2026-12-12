using VirtualMachine.Commands;
using VirtualMachine.Parsers.Results;

namespace VirtualMachine.Parsers.Links;

public class StoreParserLink : BaseCommandParserLink
{
    public override CommandParsingResult Parse(IEnumerator<string> current)
    {
        if (current.Current != "ST")
        {
            return Next(current);
        }

        var location = LocationParser.Parse(current);

        return location is not null
            ? new CommandParsingResult.Success(new Store(location))
            : new CommandParsingResult.Failure("ST requires a variable name or location");
    }
}
