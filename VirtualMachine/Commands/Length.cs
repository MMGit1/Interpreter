using VirtualMachine.Contexts;
using VirtualMachine.Values;

namespace VirtualMachine.Commands;

public sealed class Length : ICommand
{
    public void Execute(Context context)
    {
        IValue value = context.Pop();

        if (value is ArrayValue array)
        {
            context.Push(new IntegerValue(array.Length));
            return;
        }

        if (value is StringValue stringValue)
        {
            context.Push(new IntegerValue(stringValue.Length));
            return;
        }

        if (value is SExpressionValue sExpression)
        {
            context.Push(new IntegerValue(sExpression.Length));
            return;
        }

        throw new InvalidOperationException("Array, string or S-expression expected");
    }
}
