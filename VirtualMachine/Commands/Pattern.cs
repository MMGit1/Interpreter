using VirtualMachine.Contexts;
using VirtualMachine.Values;

namespace VirtualMachine.Commands;

public sealed class Pattern(
    string type,
    string? name = null,
    int argumentCount = 0) : ICommand
{
    public void Execute(Context context)
    {
        IValue value = context.Pop();

        bool matches = type switch
        {
            "#int" => value is IntegerValue,
            "#string" => value is StringValue,
            "#array" => value is ArrayValue,
            "#sexp" => value is SExpressionValue,
            "Tag" => value is SExpressionValue sexp &&
                     sexp.Name == name && sexp.Length == argumentCount,
            _ => throw new InvalidOperationException("Unknown pattern")
        };

        context.Push(new IntegerValue(matches ? 1 : 0));
    }
}
