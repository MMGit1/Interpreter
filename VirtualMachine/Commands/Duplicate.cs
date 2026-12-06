using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Duplicate : ICommand
{
    public void Execute(Context context)
    {
        context.Push(context.Peek());
    }
}
