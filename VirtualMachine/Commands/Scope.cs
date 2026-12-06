using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Scope : ICommand
{
    public void Execute(Context context)
    {
        context.PrepareScope();
    }
}
