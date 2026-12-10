using Interpreter.Context;

namespace Interpreter.Ast.Statements;

public sealed class Scope(
    IReadOnlyList<IStatement> declarations,
    IStatement body) : IStatement
{
    public void Execute(InterpreterContext context)
    {
        context.EnterScope(new(), true);

        try
        {
            foreach (var declaration in declarations)
            {
                declaration.Execute(context);
            }

            body.Execute(context);
        }
        finally
        {
            context.LeaveScope();
        }
    }
}
