using Interpreter.Context;

namespace Interpreter.Ast.Statements;

public sealed class FunctionDeclaration(
    string name,
    IReadOnlyList<string> parameters,
    IStatement body) : IStatement
{
    public string Name { get; } = name;
    public IReadOnlyList<string> Parameters { get; } = parameters;
    public IStatement Body { get; } = body;

    public void Execute(InterpreterContext context)
    {
        context.DeclareFunction(this);
    }
}
