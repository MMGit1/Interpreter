using Compiler.Parsing.Ast.Expressions;

namespace Compiler.Parsing.Ast.Statements;

public sealed record ForNode(IStatementNode Initialization, IExpressionNode Condition, IStatementNode Update, IStatementNode Body) : IStatementNode
{
    public void Accept(IStatementVisitor visitor) => visitor.Visit(this);
}
