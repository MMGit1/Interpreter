using Interpreter.Ast.Values;

namespace Interpreter.Ast.Patterns;

public sealed class ArrayPattern(IReadOnlyList<IPattern> patterns) : IPattern
{
    public bool Match(IValue value, Dictionary<string, IValue> bindings)
    {
        if (value is not ArrayValue array || array.Length != patterns.Count)
        {
            return false;
        }

        for (int i = 0; i < patterns.Count; i++)
        {
            if (!patterns[i].Match(array.Get(i), bindings))
            {
                return false;
            }
        }

        return true;
    }
}
