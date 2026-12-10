using System.Text.Json;
using Interpreter.Ast.Statements;
using Interpreter.Parser.Expressions;
using Interpreter.Parser.Results;

namespace Interpreter.Parser.Statements.Links;

public sealed class ReturnLink(IExpressionParser expressionParser) : BaseStatementParserLink
{
    public override StatementParseResult Parse(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("return", out var value))
        {
            return Next(element);
        }

        if (value.ValueKind == JsonValueKind.String && value.GetString() == "")
        {
            return new StatementParseResult.Success(new Return(null));
        }

        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("expr", out var expression))
        {
            return new StatementParseResult.Failure("Invalid return expression");
        }

        var result = expressionParser.Parse(expression);

        if (result is not ExpressionParseResult.Success success)
        {
            return new StatementParseResult.Failure(((ExpressionParseResult.Failure)result).Message);
        }

        return new StatementParseResult.Success(new Return(success.Expression));
    }
}
