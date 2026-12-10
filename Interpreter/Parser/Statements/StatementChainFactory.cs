using Interpreter.Parser.Expressions;
using Interpreter.Parser.Statements.Links;

namespace Interpreter.Parser.Statements;

public class StatementChainFactory(
    IExpressionParser expressionParser)
    : IStatementChainFactory
{
    public IStatementParserLink Create(IStatementParser parser)
    {
        return new ArrayAssignmentLink(expressionParser)
            .AddNext(new AssignmentLink(expressionParser))
            .AddNext(new SequenceLink(parser))
            .AddNext(new ScopeLink(parser))
            .AddNext(new CallLink(expressionParser))
            .AddNext(new ReturnLink(expressionParser))
            .AddNext(new ReadLink())
            .AddNext(new WriteLink(expressionParser))
            .AddNext(new SkipLink())
            .AddNext(new IfLink(parser, expressionParser))
            .AddNext(new SwitchLink(parser, expressionParser))
            .AddNext(new WhileLink(parser, expressionParser))
            .AddNext(new DoWhileLink(parser, expressionParser));
    }
}
