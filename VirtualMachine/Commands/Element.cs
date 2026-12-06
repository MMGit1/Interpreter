using VirtualMachine.Contexts;
using VirtualMachine.Values;

namespace VirtualMachine.Commands;

public sealed class Element : ICommand
{
    public void Execute(Context context)
    {
        if (context.Pop() is not IntegerValue index)
        {
            throw new InvalidOperationException("Integer value expected");
        }

        IValue value = context.Pop();

        if (value is ArrayValue array)
        {
            context.Push(array.Get(index.Value));
            return;
        }

        if (value is StringValue stringValue)
        {
            context.Push(stringValue.Get(index.Value));
            return;
        }

        if (value is SExpressionValue sExpression)
        {
            context.Push(sExpression.Get(index.Value));
            return;
        }

        throw new InvalidOperationException("Array, string or S-expression expected");
    }
}
