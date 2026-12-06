using Interpreter.Ast.Values;

namespace Interpreter.Ast.Patterns;

public sealed class WildcardPattern : IPattern
{
    public bool Match(IValue value, Dictionary<string, IValue> bindings)
    {
        return true;
    }
}
