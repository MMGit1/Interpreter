using System.Text.Json;
using Interpreter.Ast.Statements;
using Interpreter.Parser.Results;

namespace Interpreter.Parser.Statements.Links;

public sealed class ScopeLink(IStatementParser statementParser) : BaseStatementParserLink
{
    public override StatementParseResult Parse(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("scope", out var scope))
        {
            return Next(element);
        }

        if (scope.ValueKind != JsonValueKind.Object ||
            !scope.TryGetProperty("decls", out var declarationsElement) ||
            declarationsElement.ValueKind != JsonValueKind.Array ||
            !scope.TryGetProperty("body", out var body))
        {
            return new StatementParseResult.Failure("Scope requires declarations and a body");
        }

        var declarations = new List<IStatement>();

        foreach (var declaration in declarationsElement.EnumerateArray())
        {
            var result = ParseDeclaration(declaration);

            if (result is not StatementParseResult.Success success)
            {
                return result;
            }

            declarations.Add(success.Statement);
        }

        var bodyResult = statementParser.Parse(body);

        if (bodyResult is not StatementParseResult.Success bodySuccess)
        {
            return bodyResult;
        }

        return new StatementParseResult.Success(new Scope(declarations, bodySuccess.Statement));
    }

    private StatementParseResult ParseDeclaration(JsonElement declaration)
    {
        if (declaration.ValueKind != JsonValueKind.Object ||
            !declaration.TryGetProperty("name", out var nameElement) ||
            nameElement.ValueKind != JsonValueKind.String ||
            string.IsNullOrEmpty(nameElement.GetString()) ||
            !declaration.TryGetProperty("spec", out var spec))
        {
            return new StatementParseResult.Failure("Invalid declaration");
        }

        string name = nameElement.GetString()!;

        if (spec.ValueKind == JsonValueKind.String && spec.GetString() == "var")
        {
            return new StatementParseResult.Success(new VariableDeclaration(name));
        }

        if (spec.ValueKind != JsonValueKind.Object ||
            !spec.TryGetProperty("fun", out var function) ||
            function.ValueKind != JsonValueKind.Object ||
            !function.TryGetProperty("args", out var parametersElement) ||
            parametersElement.ValueKind != JsonValueKind.Array ||
            !function.TryGetProperty("body", out var body))
        {
            return new StatementParseResult.Failure("Invalid function declaration");
        }

        var parameters = new List<string>();

        foreach (var parameter in parametersElement.EnumerateArray())
        {
            if (parameter.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(parameter.GetString()))
            {
                return new StatementParseResult.Failure("Invalid function parameter");
            }

            string parameterName = parameter.GetString()!;

            if (parameters.Contains(parameterName))
            {
                return new StatementParseResult.Failure("Duplicate function parameter");
            }

            parameters.Add(parameterName);
        }

        var bodyResult = statementParser.Parse(body);

        if (bodyResult is not StatementParseResult.Success success)
        {
            return bodyResult;
        }

        return new StatementParseResult.Success(new FunctionDeclaration(name, parameters, success.Statement));
    }
}
