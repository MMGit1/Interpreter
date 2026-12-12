using Compiler.Parsing.Ast.Expressions;

namespace Compiler.Parsing.Ast.Statements;

public sealed record VariableDeclarationNode(IReadOnlyList<(string Name, IExpressionNode? Initializer)> Variables) : IStatementNode
{
    public void Accept(IStatementVisitor visitor) => visitor.Visit(this);
}
