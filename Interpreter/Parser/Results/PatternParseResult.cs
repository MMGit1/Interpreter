using Interpreter.Ast.Patterns;

namespace Interpreter.Parser.Results;

public abstract record PatternParseResult
{
    private PatternParseResult() { }

    public sealed record Success(IPattern Pattern) : PatternParseResult;

    public sealed record Failure(string Message) : PatternParseResult;
}
