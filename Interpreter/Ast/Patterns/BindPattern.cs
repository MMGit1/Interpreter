using Interpreter.Ast.Values;

namespace Interpreter.Ast.Patterns;

public sealed class BindPattern(string name, IPattern pattern) : IPattern
{
    public bool Match(IValue value, Dictionary<string, IValue> bindings)
    {
        if (!pattern.Match(value, bindings))
        {
            return false;
        }

        bindings[name] = value;

        return true;
    }
}
