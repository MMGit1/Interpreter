using Interpreter.Ast.Values;
using Interpreter.Context;

namespace Interpreter.Ast.Expressions;

public sealed class FunctionCall(
    string name,
    IReadOnlyList<IExpression> arguments) : IExpression
{
    public IValue Evaluate(InterpreterContext context)
    {
        return context.CallFunction(name, arguments);
    }
}
