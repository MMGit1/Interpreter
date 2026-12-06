using Interpreter.Ast.Values;

namespace Interpreter.Ast.Patterns;

public sealed class TypePattern(string type) : IPattern
{
    public bool Match(IValue value, Dictionary<string, IValue> bindings)
    {
        return type switch
        {
            "#int" => value is IntegerValue,
            "#string" => value is StringValue,
            "#array" => value is ArrayValue,
            "#sexp" => value is SExpressionValue,
            _ => false
        };
    }
}
