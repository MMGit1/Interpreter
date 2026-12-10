using System.Text.Json;
using Interpreter.Ast.Expressions;
using Interpreter.Parser.Results;

namespace Interpreter.Parser.Expressions;

public sealed class FunctionCallLink(IExpressionParser expressionParser) : BaseExpressionParserLink
{
    public override ExpressionParseResult Parse(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("call", out var call))
        {
            return Next(element);
        }

        if (call.ValueKind != JsonValueKind.Object ||
            !call.TryGetProperty("fun", out var name) ||
            name.ValueKind != JsonValueKind.String ||
            string.IsNullOrEmpty(name.GetString()) ||
            !call.TryGetProperty("args", out var argumentsElement) ||
            argumentsElement.ValueKind != JsonValueKind.Array)
        {
            return new ExpressionParseResult.Failure("Invalid function call");
        }

        var arguments = new List<IExpression>();

        foreach (var argument in argumentsElement.EnumerateArray())
        {
            var result = expressionParser.Parse(argument);

            if (result is not ExpressionParseResult.Success success)
            {
                return result;
            }

            arguments.Add(success.Expression);
        }

        return new ExpressionParseResult.Success(new FunctionCall(name.GetString()!, arguments));
    }
}
