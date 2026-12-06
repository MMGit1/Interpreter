using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Leave : ICommand
{
    public void Execute(Context context)
    {
        context.LeaveScope();
    }
}
