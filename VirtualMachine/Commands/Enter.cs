using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Enter : ICommand
{
    public void Execute(Context context)
    {
        context.EnterScope();
    }
}
