using AssemblyGenerator.CodeGeneration;
using VirtualMachine.Parsers;
using VirtualMachine.Parsers.Results;

namespace AssemblyGenerator;

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: AssemblyGenerator <stack program> <output file>");
            return 1;
        }

        using var input = File.OpenText(args[0]);
        var parsing = new ProgramParser(new CommandChainFactory()).Parse(input);

        if (parsing is ProgramParsingResult.Failure parsingFailure)
        {
            Console.Error.WriteLine(parsingFailure.ErrorMessage);
            return 1;
        }

        var commands = ((ProgramParsingResult.Success)parsing).Commands;
        var result = new X86Generator().Generate(commands);

        if (result is AssemblyGenerationResult.Failure failure)
        {
            Console.Error.WriteLine(failure.ErrorMessage);
            return 1;
        }

        File.WriteAllText(args[1], ((AssemblyGenerationResult.Success)result).Assembly);
        return 0;
    }
}
