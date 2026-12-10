using Interpreter.Context;

namespace Interpreter.Ast.Statements;

public sealed class VariableDeclaration(string name) : IStatement
{
    public void Execute(InterpreterContext context)
    {
        context.DeclareVariable(name);
    }
}
