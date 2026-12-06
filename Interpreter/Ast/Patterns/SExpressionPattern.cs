using Interpreter.Ast.Values;

namespace Interpreter.Ast.Patterns;

public sealed class SExpressionPattern(
    string name,
    IReadOnlyList<IPattern> patterns) : IPattern
{
    public bool Match(IValue value, Dictionary<string, IValue> bindings)
    {
        if (value is not SExpressionValue sexp ||
            sexp.Name != name || sexp.Length != patterns.Count)
        {
            return false;
        }

        for (int i = 0; i < patterns.Count; i++)
        {
            if (!patterns[i].Match(sexp.Get(i), bindings))
            {
                return false;
            }
        }

        return true;
    }
}
