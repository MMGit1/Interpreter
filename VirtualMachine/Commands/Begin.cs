using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Begin(int argumentCount, int localCount) : ICommand
{
    public void Execute(Context context)
    {
        context.Begin(argumentCount, localCount);
    }
}
