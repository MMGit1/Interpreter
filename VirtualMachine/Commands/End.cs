using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class End : ICommand
{
    public void Execute(Context context)
    {
        context.End();
    }
}
