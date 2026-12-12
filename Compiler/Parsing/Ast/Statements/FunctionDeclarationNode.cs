namespace Compiler.Parsing.Ast.Statements;

public sealed record FunctionDeclarationNode(string Name, IReadOnlyList<string> Parameters, BlockNode Body) : IStatementNode
{
    public void Accept(IStatementVisitor visitor) => visitor.Visit(this);
}
