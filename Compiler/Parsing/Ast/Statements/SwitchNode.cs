using Compiler.Parsing.Ast.Expressions;

namespace Compiler.Parsing.Ast.Statements;

public sealed record SwitchNode(
    IExpressionNode Scrutinee,
    IReadOnlyList<SwitchBranchNode> Branches) : IStatementNode
{
    public void Accept(IStatementVisitor visitor) => visitor.Visit(this);
}
