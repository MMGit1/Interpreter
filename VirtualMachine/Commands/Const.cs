using VirtualMachine.Contexts;
using VirtualMachine.Values;

namespace VirtualMachine.Commands;

public class Const(int value) : ICommand
{
    public int Value { get; } = value;

    public void Execute(Context context)
    {
        context.Push(new IntegerValue(Value));
    }
}
