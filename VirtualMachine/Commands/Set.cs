using VirtualMachine.Contexts;
using VirtualMachine.Values;

namespace VirtualMachine.Commands;

public sealed class Set : ICommand
{
    public void Execute(Context context)
    {
        IValue value = context.Pop();

        if (context.Pop() is not IntegerValue index)
        {
            throw new InvalidOperationException("Integer value expected");
        }

        IValue destination = context.Pop();

        if (destination is ArrayValue array)
        {
            array.Set(index.Value, value);
            return;
        }

        if (destination is StringValue stringValue)
        {
            stringValue.Set(index.Value, value);
            return;
        }

        if (destination is SExpressionValue sExpression)
        {
            sExpression.Set(index.Value, value);
            return;
        }

        throw new InvalidOperationException("Array, string or S-expression expected");
    }
}
