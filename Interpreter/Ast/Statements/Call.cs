using Interpreter.Ast.Expressions;
using Interpreter.Context;

namespace Interpreter.Ast.Statements;

public sealed class Call(FunctionCall functionCall) : IStatement
{
    public void Execute(InterpreterContext context)
    {
        functionCall.Evaluate(context);
    }
}
