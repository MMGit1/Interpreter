using Interpreter.Ast.Expressions;
using Interpreter.Ast.Values;
using Interpreter.Context;
using Interpreter.Exceptions;

namespace Interpreter.Ast.Statements;

public sealed class Return(IExpression? expression) : IStatement
{
    public void Execute(InterpreterContext context)
    {
        context.EnsureInsideFunction();
        throw new ReturnException(expression?.Evaluate(context) ?? new IntegerValue(0));
    }
}
