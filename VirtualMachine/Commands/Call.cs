using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Call(string name) : ICommand
{
    public void Execute(Context context)
    {
        context.Call(name);
    }
}
