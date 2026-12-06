using System.Text.Json;
using Interpreter.Ast.Patterns;
using Interpreter.Ast.Values;
using Interpreter.Parser.Results;

namespace Interpreter.Parser.Patterns;

public sealed class PatternParser
{
    public PatternParseResult Parse(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out int number))
        {
            return new PatternParseResult.Success(new LiteralPattern(new IntegerValue(number)));
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            string value = element.GetString()!;

            IPattern pattern = value is "#int" or "#string" or "#array" or "#sexp"
                ? new TypePattern(value)
                : new LiteralPattern(new StringValue(value));

            return new PatternParseResult.Success(pattern);
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return new PatternParseResult.Failure("Unknown pattern");
        }

        if (element.TryGetProperty("wildcard", out var wildcard))
        {
            if (wildcard.ValueKind != JsonValueKind.Array || wildcard.GetArrayLength() != 0)
            {
                return new PatternParseResult.Failure("Invalid wildcard pattern");
            }

            return new PatternParseResult.Success(new WildcardPattern());
        }

        if (element.TryGetProperty("bind", out var bind))
        {
            return ParseBinding(bind);
        }

        if (element.TryGetProperty("array", out var array))
        {
            return ParseElements(array, patterns => new ArrayPattern(patterns));
        }

        if (element.TryGetProperty("sexp", out var sexp))
        {
            if (sexp.ValueKind == JsonValueKind.String && element.TryGetProperty("args", out var arguments))
            {
                return ParseElements(arguments, patterns => new SExpressionPattern(sexp.GetString()!, patterns));
            }

            return new PatternParseResult.Failure("S-expression pattern requires a name and arguments");
        }

        return new PatternParseResult.Failure("Unknown pattern");
    }

    private PatternParseResult ParseBinding(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("name", out var name) ||
            name.ValueKind != JsonValueKind.String ||
            string.IsNullOrEmpty(name.GetString()) ||
            !element.TryGetProperty("pattern", out var pattern))
        {
            return new PatternParseResult.Failure("Binding requires a name and pattern");
        }

        var result = Parse(pattern);

        return result is PatternParseResult.Success success
            ? new PatternParseResult.Success(new BindPattern(name.GetString()!, success.Pattern))
            : result;
    }

    private PatternParseResult ParseElements(
        JsonElement element,
        Func<IReadOnlyList<IPattern>, IPattern> createPattern)
    {
        if (element.ValueKind != JsonValueKind.Array)
        {
            return new PatternParseResult.Failure("Patterns must be an array");
        }

        var patterns = new List<IPattern>();

        foreach (var item in element.EnumerateArray())
        {
            var result = Parse(item);

            if (result is not PatternParseResult.Success success)
            {
                return result;
            }

            patterns.Add(success.Pattern);
        }

        return new PatternParseResult.Success(createPattern(patterns));
    }
}
