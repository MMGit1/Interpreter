using System.Text.Json;
using Interpreter.Ast.Expressions;
using Interpreter.Ast.Statements;
using Interpreter.Parser.Expressions;
using Interpreter.Parser.Results;

namespace Interpreter.Parser.Statements.Links;

public sealed class CallLink(IExpressionParser expressionParser) : BaseStatementParserLink
{
    public override StatementParseResult Parse(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("call", out _))
        {
            return Next(element);
        }

        var result = expressionParser.Parse(element);

        if (result is ExpressionParseResult.Success { Expression: FunctionCall functionCall })
        {
            return new StatementParseResult.Success(new Call(functionCall));
        }

        return new StatementParseResult.Failure("Invalid function call");
    }
}
