using Interpreter.Ast.Values;

namespace Interpreter.Ast.Patterns;

public interface IPattern
{
    bool Match(IValue value, Dictionary<string, IValue> bindings);
}
