using Compiler.Parsing.Ast.Expressions;

namespace Compiler.Parsing.Ast.Statements;

public sealed record CallNode(FunctionCallNode Call) : IStatementNode
{
    public void Accept(IStatementVisitor visitor) => visitor.Visit(this);
}
