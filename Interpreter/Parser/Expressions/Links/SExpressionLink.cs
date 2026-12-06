using System.Text.Json;
using Interpreter.Ast.Expressions;
using Interpreter.Parser.Results;

namespace Interpreter.Parser.Expressions;

public sealed class SExpressionLink(IExpressionParser expressionParser)
    : BaseExpressionParserLink
{
    public override ExpressionParseResult Parse(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("sexp", out JsonElement sexpElement))
        {
            return Next(element);
        }

        JsonElement nameElement;
        JsonElement argumentsElement;

        if (sexpElement.ValueKind == JsonValueKind.String)
        {
            nameElement = sexpElement;
            element.TryGetProperty("args", out argumentsElement);
        }
        else if (sexpElement.ValueKind == JsonValueKind.Object)
        {
            sexpElement.TryGetProperty("name", out nameElement);
            sexpElement.TryGetProperty("arguments", out argumentsElement);
        }
        else
        {
            return new ExpressionParseResult.Failure("Invalid S-expression");
        }

        if (nameElement.ValueKind != JsonValueKind.String ||
            argumentsElement.ValueKind != JsonValueKind.Array)
        {
            return new ExpressionParseResult.Failure(
                "S-expression requires a name and argument array"
            );
        }

        var arguments = new List<IExpression>();

        foreach (var argumentElement in argumentsElement.EnumerateArray())
        {
            var result = expressionParser.Parse(argumentElement);

            if (result is not ExpressionParseResult.Success success)
            {
                return result;
            }

            arguments.Add(success.Expression);
        }

        return new ExpressionParseResult.Success(
            new SExpression(nameElement.GetString()!, arguments)
        );
    }
}
