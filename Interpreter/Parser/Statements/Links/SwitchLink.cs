using System.Text.Json;
using Interpreter.Ast.Statements;
using Interpreter.Parser.Expressions;
using Interpreter.Parser.Patterns;
using Interpreter.Parser.Results;

namespace Interpreter.Parser.Statements.Links;

public sealed class SwitchLink(
    IStatementParser statementParser,
    IExpressionParser expressionParser) : BaseStatementParserLink
{
    private readonly PatternParser _patternParser = new();

    public override StatementParseResult Parse(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("switch", out var switchElement))
        {
            return Next(element);
        }

        if (switchElement.ValueKind != JsonValueKind.Object ||
            !switchElement.TryGetProperty("scrutinee", out var scrutinee) ||
            !switchElement.TryGetProperty("branches", out var branchesElement) ||
            branchesElement.ValueKind != JsonValueKind.Array ||
            branchesElement.GetArrayLength() == 0)
        {
            return new StatementParseResult.Failure("Switch requires a scrutinee and branches");
        }

        var expressionResult = expressionParser.Parse(scrutinee);

        if (expressionResult is not ExpressionParseResult.Success expressionSuccess)
        {
            return new StatementParseResult.Failure(
                ((ExpressionParseResult.Failure)expressionResult).Message
            );
        }

        var branches = new List<SwitchBranch>();

        foreach (var branch in branchesElement.EnumerateArray())
        {
            if (branch.ValueKind != JsonValueKind.Object ||
                !branch.TryGetProperty("pattern", out var pattern) ||
                !branch.TryGetProperty("branch", out var body))
            {
                return new StatementParseResult.Failure("Branch requires a pattern and statement");
            }

            var patternResult = _patternParser.Parse(pattern);

            if (patternResult is not PatternParseResult.Success patternSuccess)
            {
                return new StatementParseResult.Failure(
                    ((PatternParseResult.Failure)patternResult).Message
                );
            }

            var bodyResult = statementParser.Parse(body);

            if (bodyResult is not StatementParseResult.Success bodySuccess)
            {
                return bodyResult;
            }

            branches.Add(new SwitchBranch(patternSuccess.Pattern, bodySuccess.Statement));
        }

        return new StatementParseResult.Success(new Switch(expressionSuccess.Expression, branches));
    }
}
