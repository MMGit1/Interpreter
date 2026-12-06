using Interpreter.Ast.Values;

namespace Interpreter.Ast.Patterns;

public sealed class LiteralPattern(IValue expected) : IPattern
{
    public bool Match(IValue value, Dictionary<string, IValue> bindings)
    {
        return Equals(expected, value);
    }
}
